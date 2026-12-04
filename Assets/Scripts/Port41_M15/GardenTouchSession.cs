using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenGarden;

public enum GardenTouchScene { Zen, Big, Hover }

/// <summary>Owns garden gestures, tool targeting, and the camera state for one visible garden.</summary>
[DisallowMultipleComponent]
public sealed class GardenTouchSession : MonoBehaviour
{
    private sealed class PotView
    {
        public GameObject root;
        public HoverGardenPotData hoverPot;
    }

    public static GardenTouchSession Current { get; private set; }
    public GameObject WorldRoot { get; private set; }
    public GardenCamera ViewCamera { get; private set; }
    public Garden BigGarden { get; private set; }
    public GardenEquipment HighlightedEquipment { get; private set; }
    public bool IsDraggingTool => toolPointer.HasValue;
    internal bool IsHandlingBigGardenAction => scene == GardenTouchScene.Big
        && (IsDraggingTool || toolSelected || bagCard != null);
    public bool LastDropApplied { get; private set; }
    public GardenUnifiedData ZenProgress => zenData;

    private static readonly string[] GardenWorlds =
    {
        "garden/Garden", "garden/biggarden/GardenPrefab", "background/sprites/GardenBattle"
    };
    private const int HoverColumns = 9;
    private const int HoverRows = 5;
    private const float TargetRadius = 0.8f;

    private BaseMenu owner;
    private GardenTouchScene scene;
    private Camera cameraView;
    private Vector3 previousCameraPosition;
    private float previousCameraSize;
    private Color previousCameraBackground;
    private bool previousOrthographic;
    private GardenCamera previousGardenCamera;
    private bool previousGardenCameraEnabled;
    private EvolutionModeSaves saves;
    private GardenUnifiedData zenData;
    private BigGardenData bigData;
    private HoverGardenInterface hoverInterface;
    private HoverGardenManager hoverManager;
    private readonly List<PotView> pots = new List<PotView>();
    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private PointerEventData raycastProbe;
    private RectTransform feedback;
    private TextMeshProUGUI feedbackText;
    private RectTransform dropMarker;
    private GameObject fishRod;
    private int? toolPointer;
    private Vector2 toolStart;
    private GardenTouchTool tool;
    private HoverGardenDragItem hoverItem;
    private GardenTool zenTool;
    private bool toolSelected;
    private bool reselectingTool;
    private TreasureCardData bagCard;
    private RectTransform bigToolViewport;
    private float feedbackUntil;
    private int zenPage;
    private bool inventoryTab;
    private bool bigDirty;
    private bool closing;
    private readonly Vector3[] playAreaCorners = new Vector3[4];
    private Rect previousPlayArea;
    private Transform hoverArtwork;
    private Bounds hoverArtworkBounds;
    private SpriteRenderer hoverGround;

    public static GardenTouchSession Attach(BaseMenu menu, GardenTouchScene scene)
    {
        if (menu == null || !Application.isPlaying || Camera.main == null) return null;
        var current = menu.GetComponent<GardenTouchSession>();
        if (current != null) return current;
        current = menu.gameObject.AddComponent<GardenTouchSession>();
        current.StartSession(menu, scene);
        return current;
    }

    private void StartSession(BaseMenu menu, GardenTouchScene mode)
    {
        owner = menu;
        scene = mode;
        var prefab = Resources.Load<GameObject>(GardenWorlds[(int)mode]);
        if (prefab == null) return;
        if (Current != null && Current != this) Current.CloseScene();
        Current = this;
        saves = EvolutionModeSaves.Current;
        cameraView = Camera.main;
        previousCameraPosition = cameraView.transform.position;
        previousCameraSize = cameraView.orthographicSize;
        previousCameraBackground = cameraView.backgroundColor;
        previousOrthographic = cameraView.orthographic;
        previousGardenCamera = cameraView.GetComponent<GardenCamera>();
        if (previousGardenCamera != null)
        {
            previousGardenCameraEnabled = previousGardenCamera.enabled;
            previousGardenCamera.enabled = false;
        }
        // Keep the world present behind child menus while the owner and its gestures are suspended.
        WorldRoot = Instantiate(prefab);
        WorldRoot.name = prefab.name;
        BigGarden = WorldRoot.GetComponentInChildren<Garden>(true);
        hoverInterface = menu as HoverGardenInterface;
        var bounds = GetBounds();
        if (hoverInterface != null) FitHoverArt(bounds);
        cameraView.transform.position = new Vector3(bounds.center.x, bounds.center.y, -24f);
        ViewCamera = WorldRoot.GetComponentInChildren<GardenCamera>(true);
        if (ViewCamera == null)
        {
            ViewCamera = WorldRoot.AddComponent<GardenCamera>();
        }
        ViewCamera.enabled = true;
        float fit = Mathf.Max(bounds.extents.y, bounds.extents.x / Mathf.Max(1f, cameraView.aspect));
        float size = mode == GardenTouchScene.Big ? Mathf.Min(fit, 5.2f) : fit;
        if (mode == GardenTouchScene.Big) cameraView.backgroundColor = new Color(0.19f, 0.28f, 0.14f);
        if (hoverInterface != null && hoverInterface.CameraSize > 0) size = hoverInterface.CameraSize;
        ViewCamera.Configure(cameraView, bounds, size);
        RefreshHoverViewport();

        BuildFeedback();
        BindTools();
        switch (mode)
        {
            case GardenTouchScene.Zen:
                zenData = GardenData.GetData();
                if (menu is GardenUI garden) garden.BindWorld(WorldRoot);
                SetZenPage(0);
                break;
            case GardenTouchScene.Big:
                InitializeBigGarden();
                break;
            case GardenTouchScene.Hover:
                InitializeHoverGarden();
                break;
        }
    }

    private void FitHoverArt(Bounds target)
    {
        // The scenery prefab is authored in a corner of its source scene. Move
        // its renderers as a group before adding tool/plant objects to WorldRoot.
        var sprites = WorldRoot.GetComponentsInChildren<SpriteRenderer>();
        if (sprites.Length == 0) return;
        Bounds artwork = sprites[0].bounds;
        foreach (var sprite in sprites)
            artwork.Encapsulate(sprite.bounds);
        if (artwork.size.x <= 0f || artwork.size.y <= 0f) return;
        hoverArtworkBounds = artwork;
        int remaining = WorldRoot.transform.childCount;
        hoverArtwork = new GameObject("Hover garden artwork").transform;
        hoverArtwork.SetParent(WorldRoot.transform, false);
        while (remaining-- > 0)
            WorldRoot.transform.GetChild(0).SetParent(hoverArtwork, false);
        var groundTile = Resources.Load<Sprite>("garden/biggarden/tile/grass");
        if (groundTile != null)
        {
            var ground = new GameObject("Hover garden ground", typeof(SpriteRenderer));
            ground.transform.SetParent(WorldRoot.transform, true);
            ground.transform.position = target.center;
            hoverGround = ground.GetComponent<SpriteRenderer>();
            hoverGround.sprite = groundTile;
            hoverGround.drawMode = SpriteDrawMode.Tiled;
            cameraView.backgroundColor = new Color(.26f, .35f, .12f);
            hoverGround.sortingOrder = -10;
            hoverGround.color = new Color(.76f, .84f, .69f);
            hoverGround.size = target.size;
        }
        SizeHoverArtwork(target, target.size.x, target.size.y);
    }

    private void SizeHoverArtwork(Bounds target, float width, float height)
    {
        if (hoverArtwork == null) return;
        float scale = Mathf.Min(width / hoverArtworkBounds.size.x, height / hoverArtworkBounds.size.y);
        if (scale <= 0f) return;
        hoverArtwork.localScale = Vector3.one * scale;
        Vector3 localCenter = WorldRoot.transform.InverseTransformPoint(hoverArtworkBounds.center);
        hoverArtwork.localPosition = WorldRoot.transform.InverseTransformPoint(target.center) - localCenter * scale;
    }

    private void LateUpdate() => RefreshHoverViewport();

    private void RefreshHoverViewport()
    {
        if (hoverInterface == null || hoverInterface.PlayArea == null || ViewCamera == null) return;
        var canvas = hoverInterface.GetComponentInParent<Canvas>();
        Camera eventCamera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.rootCanvas.worldCamera : null;
        hoverInterface.PlayArea.GetWorldCorners(playAreaCorners);
        Vector2 low = RectTransformUtility.WorldToScreenPoint(eventCamera, playAreaCorners[0]);
        Vector2 high = low;
        for (int i = 1; i < playAreaCorners.Length; i++)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(eventCamera, playAreaCorners[i]);
            low = Vector2.Min(low, point);
            high = Vector2.Max(high, point);
        }
        // Whole-pixel bounds prevent insignificant camera/canvas float jitter
        // from restarting a pan gesture.
        var area = Rect.MinMaxRect(Mathf.Round(low.x), Mathf.Round(low.y), Mathf.Round(high.x), Mathf.Round(high.y));
        if (area == previousPlayArea || area.width <= 1f || area.height <= 1f) return;
        previousPlayArea = area;
        ViewCamera.FitViewport(area);
        if (cameraView == null || cameraView.pixelRect.height <= 0) return;
        // Frame the large backdrop and scenery against the real window, including its side panel offset.
        float worldPerPixel = 2f * ViewCamera.TargetSize * ViewCamera.TargetZoom / cameraView.pixelRect.height;
        float width = area.width * worldPerPixel;
        float height = area.height * worldPerPixel;
        SizeHoverArtwork(ViewCamera.WorldBounds, width * .92f, height * 1.15f);
        if (hoverGround != null)
        {
            // Fill the whole camera output behind the wooden frame, even when the
            // authored play area and the camera have different horizontal centers.
            float fullHeight = 2f * ViewCamera.TargetSize * ViewCamera.TargetZoom;
            hoverGround.size = new Vector2(fullHeight * cameraView.aspect, fullHeight) / GardenCamera.MinZoom
                + (Vector2)ViewCamera.WorldBounds.size;
        }
    }

    private Bounds GetBounds()
    {
        if (hoverInterface != null && hoverInterface.SceneSize.x > 0 && hoverInterface.SceneSize.y > 0)
            return new Bounds(hoverInterface.SceneCenter, hoverInterface.SceneSize);
        if (BigGarden != null && BigGarden.tilemap != null && BigGarden.tilemap.TryGetComponent<Renderer>(out var map))
            return map.bounds;
        var gardenBackground = WorldRoot.GetComponentInChildren<GardenBackground>(true);
        if (gardenBackground != null && gardenBackground.main != null)
        {
            gardenBackground.main.gameObject.SetActive(true);
            if (gardenBackground.morning != null) gardenBackground.morning.gameObject.SetActive(false);
            if (gardenBackground.night != null) gardenBackground.night.gameObject.SetActive(false);
            return gardenBackground.main.bounds;
        }
        var renderers = WorldRoot.GetComponentsInChildren<Renderer>();
        bool any = false;
        Bounds bounds = default;
        foreach (var renderer in renderers)
        {
            if (renderer.bounds.size.sqrMagnitude < 0.1f) continue;
            if (any) bounds.Encapsulate(renderer.bounds);
            else { bounds = renderer.bounds; any = true; }
        }
        return any ? bounds : new Bounds(WorldRoot.transform.position, new Vector3(18, 10, 0));
    }

    private void InitializeBigGarden()
    {
        bigData = saves.LoadBigGarden(out var source);
        if (BigGarden == null) return;
        Garden.Instance = BigGarden;
        if (owner is BigGardenUI ui)
        {
            ui.garden = BigGarden;
            BigGarden.ui = ui;
        }
        if (BigGarden.player != null)
        {
            BigGarden.player.garden = BigGarden;
            if (source == JsonSaveSource.Primary || source == JsonSaveSource.Backup)
                BigGarden.player.transform.position = bigData.playerPosition;
        }
        BigGarden.tilemap?.RefreshAllTiles();
        FocusBigGardenPlot(source != JsonSaveSource.Primary && source != JsonSaveSource.Backup);
        TreasureData.LoadLocalProgress();
        foreach (var entry in TreasureData.equipmentData)
            if (entry != null && entry.set) GardenEquipment.SetEquipment(BigGarden, entry);
        foreach (var plant in bigData.plants)
            if (plant != null && BigGarden.tilemap != null)
                SpawnPot(BigGarden.tilemap.GetCellCenterWorld(new Vector3Int(plant.thePlantColumn, plant.thePlantRow, 0)),
                    "garden/GardenBigPot", plantType: plant.thePlantType);
    }

    private void FocusBigGardenPlot(bool useStartingPlot)
    {
        if (BigGarden.freeBox == null || BigGarden.tilemap == null || ViewCamera == null) return;
        Vector2 near = BigGarden.player != null ? BigGarden.player.transform.position : ViewCamera.WorldBounds.center;
        float closest = float.PositiveInfinity;
        Vector2 plot = default;
        foreach (var cell in BigGarden.freeBox.cellBounds.allPositionsWithin)
        {
            if (!BigGarden.freeBox.HasTile(cell)) continue;
            Vector2 point = BigGarden.tilemap.GetCellCenterWorld(cell);
            float distance = (point - near).sqrMagnitude;
            if (distance >= closest) continue;
            closest = distance;
            plot = point;
        }
        if (float.IsInfinity(closest)) return;
        if (BigGarden.player != null && useStartingPlot)
        {
            BigGarden.player.transform.position = plot;
            if (BigGarden.player.rb != null) BigGarden.player.rb.position = plot;
            near = plot;
        }
        ViewCamera.Focus(near);
    }

    private void InitializeHoverGarden()
    {
        hoverManager = WorldRoot.GetComponent<HoverGardenManager>();
        if (hoverManager == null)
        {
            hoverManager = WorldRoot.AddComponent<HoverGardenManager>();
        }
        var run = hoverManager.LoadLocalProgress();
        hoverInterface.Bind(hoverManager);
        hoverManager.BindExistingShop(hoverInterface);
        foreach (var pot in run.pots)
        {
            if (pot == null || pot.column < 0 || pot.column >= HoverColumns || pot.row < 0 || pot.row >= HoverRows) continue;
            var savedPlant = run.plants.Find(plant =>
                plant != null && plant.thePlantColumn == pot.column && plant.thePlantRow == pot.row);
            SpawnPot(HoverCellCenter(pot.column, pot.row), "garden/GardenPot",
                hoverPot: pot, plantType: savedPlant?.thePlantType);
        }
        BindHoverSlots();
        AddHoverPanelButton(hoverInterface.HelpButton, panel => panel.Help);
        AddHoverPanelButton(hoverInterface.ResearchButton, panel => panel.Research);
        AddHoverPanelButton(hoverInterface.ShopButton, panel => panel.Workshop);
        AddHoverPanelButton(hoverInterface.SellInventoryButton, panel => panel.InventoryManagement);
        AddHoverPanelButton(hoverInterface.BlacklistButton, panel => panel.InventoryManagement);
    }

    private void AddHoverPanelButton(TheButton button, Func<HoverGardenPanel, RectTransform> selectPage)
    {
        if (button == null) return;
        button.theEvent ??= new UnityEngine.Events.UnityEvent();
        button.theEvent.AddListener(() =>
        {
            var prefab = Resources.Load<GameObject>("ui/prefabs/HoverGardenPanel");
            if (!(owner.PushPrefab(prefab) is HoverGardenPanel panel)) return;
            panel.Bind(hoverManager);
            panel.ShowPanel(selectPage(panel));
        });
    }

    public void SetZenPage(int page)
    {
        if (zenData == null || WorldRoot == null) return;
        zenPage = Mathf.Clamp(page, 0, Mathf.Max(0, zenData.totalPages - 1));
        foreach (var pot in pots)
        {
            if (pot.root == null) continue;
            pot.root.SetActive(false);
            Destroy(pot.root);
        }
        pots.Clear();
        if (owner is GardenUI ui) ui.gardenPlants.Clear();
        var positions = WorldRoot.transform.Find("Position");
        if (positions == null) return;
        foreach (var plant in zenData.allPlants)
        {
            if (plant == null || plant.page != zenPage) continue;
            var marker = positions.Find($"Line{plant.thePlantRow}/Pos{plant.thePlantColumn}");
            if (marker != null) SpawnPot(marker.position, "garden/GardenPot", plant);
        }
        if (pots.Count == 0)
        {
            var marker = positions.Find("Line1/Pos3");
            if (marker != null) SpawnPot(marker.position, "garden/GardenPot");
        }
    }

    private void SpawnPot(Vector2 position, string path, GardenPlantData plant = null, HoverGardenPotData hoverPot = null,
        MixData.PlantType? plantType = null)
    {
        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null) return;
        var root = Instantiate(prefab, position, Quaternion.identity, WorldRoot.transform);
        pots.Add(new PotView { root = root, hoverPot = hoverPot });
        plantType ??= plant?.thePlantType;
        if (plantType.HasValue) AddPlantPreview(root, plantType.Value);
        if (plant != null && owner is GardenUI ui)
        {
            if (!root.TryGetComponent<GardenPlant>(out var component)) component = root.AddComponent<GardenPlant>();
            component.data = plant;
            component.plantAxis = root.transform.Find("Garden saved plant preview");
            ui.gardenPlants.Add(component);
        }
    }

    private static void AddPlantPreview(GameObject pot, MixData.PlantType plantType)
    {
        var prefab = GameAPP.prePlantPrefab[(int)plantType] ?? GameAPP.plantPrefab[(int)plantType];
        if (prefab == null || pot.transform.Find("Garden saved plant preview") != null) return;
        Sprite portrait = null;
        foreach (var view in prefab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (view.sprite == null || view.name.Equals("Shadow", StringComparison.OrdinalIgnoreCase)) continue;
            portrait = view.sprite;
            break;
        }
        if (portrait == null) return;
        var target = new GameObject("Garden saved plant preview", typeof(SpriteRenderer));
        target.transform.SetParent(pot.transform, false);
        var renderer = target.GetComponent<SpriteRenderer>();
        renderer.sprite = portrait;
        foreach (var view in pot.GetComponentsInChildren<SpriteRenderer>())
        {
            if (view == renderer || view.sortingOrder < renderer.sortingOrder) continue;
            renderer.sortingLayerID = view.sortingLayerID;
            renderer.sortingOrder = view.sortingOrder + 1;
        }
        var size = portrait.bounds.size;
        target.transform.localScale = Vector3.one * (1f / Mathf.Max(0.1f, size.x, size.y));
        target.transform.localPosition = new Vector3(0, 0.5f, -0.02f);
    }

    private void BuildFeedback()
    {
        feedback = EvolutionCardPanel.MakeRect("Garden tool feedback", transform);
        feedback.anchorMin = feedback.anchorMax = Vector2.zero;
        feedback.sizeDelta = new Vector2(220, 50);
        feedbackText = EvolutionCardPanel.MakeText(feedback, "", 26, Color.white, TextAlignmentOptions.Center);
        feedbackText.raycastTarget = false;
        feedback.gameObject.SetActive(false);

        dropMarker = EvolutionCardPanel.MakeRect("Garden drop highlight", transform);
        dropMarker.anchorMin = dropMarker.anchorMax = Vector2.zero;
        dropMarker.sizeDelta = new Vector2(54, 54);
        var highlight = dropMarker.gameObject.AddComponent<Image>();
        highlight.color = new Color(0.57f, 1f, 0.46f, 0.47f);
        highlight.raycastTarget = false;
        dropMarker.gameObject.SetActive(false);
    }

    private void BindTools()
    {
        if (scene == GardenTouchScene.Hover)
        {
            if (hoverInterface.ShovelSlot != null)
                GardenToolTouch.Bind(hoverInterface.ShovelSlot.gameObject, this, GardenTouchTool.Shovel);
            return;
        }

        if (scene == GardenTouchScene.Zen)
        {
            foreach (var nativeTool in owner.GetComponentsInChildren<GardenTool>(true))
            {
                var control = nativeTool.transform.parent;
                GardenToolTouch.Bind(control != null ? control.gameObject : nativeTool.gameObject,
                    this, GardenTouchTool.Zen, nativeTool: nativeTool);
            }
            return;
        }

        foreach (var child in owner.GetComponentsInChildren<RectTransform>(true))
        {
            GardenTouchTool? kind = child.name switch
            {
                "WaterBank" => GardenTouchTool.Water,
                "FertilizeBank" => GardenTouchTool.Fertilizer,
                "BugSprayBank" => GardenTouchTool.BugSpray,
                "PhonographBank" => GardenTouchTool.Phonograph,
                "Shovel" => GardenTouchTool.Shovel,
                _ => null
            };
            if (kind.HasValue) GardenToolTouch.Bind(child.gameObject, this, kind.Value);
        }
        bigToolViewport = null;
    }

    public void SelectBagCard(TreasureCardData card)
    {
        bagCard = card;
        var slot = bigToolViewport != null ? bigToolViewport.Find("Garden carried card") : null;
        if (slot == null) return;
        slot.gameObject.SetActive(card != null);
        var text = slot.GetComponentInChildren<TMP_Text>();
        if (text != null && card != null) text.text = AlmanacMgr.GetPlantName((int)card.thePlantType);
    }

    private void BindHoverSlots()
    {
        if (hoverInterface.DockItems == null || hoverManager.Run == null) return;
        if (hoverInterface.ToolsButton != null)
        {
            hoverInterface.ToolsButton.theEvent ??= new UnityEngine.Events.UnityEvent();
            hoverInterface.ToolsButton.theEvent.AddListener(() => { inventoryTab = false; RefreshHoverSlots(); });
        }
        if (hoverInterface.PlantsButton != null)
        {
            hoverInterface.PlantsButton.theEvent ??= new UnityEngine.Events.UnityEvent();
            hoverInterface.PlantsButton.theEvent.AddListener(() => { inventoryTab = true; RefreshHoverSlots(); });
        }
        foreach (var slot in hoverInterface.DockItems)
            if (slot != null) GardenToolTouch.Bind(slot.gameObject, this, GardenTouchTool.Inventory, slot);
        RefreshHoverSlots();
    }

    private void RefreshHoverSlots()
    {
        if (toolSelected && tool == GardenTouchTool.Inventory) ClearTool();
        var run = hoverManager.Run;
        for (int i = 0; i < hoverInterface.DockItems.Length; i++)
        {
            var slot = hoverInterface.DockItems[i];
            if (slot == null) continue;
            slot.Tool = !inventoryTab && i < run.tools.Count ? run.tools[i] : null;
            slot.PlantCard = inventoryTab && i < run.inventory.Count ? run.inventory[i] : null;
            bool filled = slot.Tool != null || slot.PlantCard != null;
            slot.gameObject.SetActive(filled);
            if (!filled) continue;
            if (slot.State != null)
                slot.State.text = slot.Tool != null ? slot.Tool.tool.ToString() : AlmanacMgr.GetPlantName((int)slot.PlantCard.plant);
        }
    }

    private bool CanInteract() => owner != null && owner.isActiveAndEnabled && UIModalInput.CanReceive(owner)
        && ViewCamera != null && ViewCamera.IsConfigured;

    public bool BeginCameraPointer(int id, Vector2 screen)
    {
        if (!CanInteract() || IsDraggingTool || !InViewport(screen) || OverControl(screen)) return false;
        return ViewCamera.BeginPointer(id, screen);
    }

    public bool BeginTool(GardenTouchTool action, int id, Vector2 screen, HoverGardenDragItem item = null, GardenTool nativeTool = null)
    {
        if (!CanInteract() || toolPointer.HasValue || ViewCamera.FingerCount > 0 || ViewCamera.SuppressesPlantTap) return false;
        if (action == GardenTouchTool.Inventory && (item == null ? bagCard == null : item.Tool == null && item.PlantCard == null)) return false;
        if (action == GardenTouchTool.Zen && (nativeTool == null || !nativeTool.IsAvailable)) return false;
        reselectingTool = toolSelected && tool == action && hoverItem == item && zenTool == nativeTool;
        toolSelected = false;
        toolPointer = id;
        toolStart = screen;
        tool = action;
        hoverItem = item;
        zenTool = nativeTool;
        if (owner is GardenUI ui) ui.CancelCarriedPlant();
        LastDropApplied = false;
        feedbackUntil = 0;
        feedbackText.text = action == GardenTouchTool.Zen
            ? nativeTool is GardenItem itemTool && itemTool.itemType == Item.SuperFertilizer
                ? "超级肥料" : ZenToolName(nativeTool.type)
            : ToolName(action);
        feedback.gameObject.SetActive(true);
        PositionHud(feedback, screen + new Vector2(0f, 45f));
        return true;
    }

    public void MoveTool(int id, Vector2 screen)
    {
        if (toolPointer != id) return;
        if (!CanInteract() || IsTouchCanceled(id)) { CancelInput(); return; }
        PositionHud(feedback, screen + new Vector2(0f, 45f));
        Vector2 point = default;
        int radius = RetinaPointerInput.TapRadius;
        bool hasWorld = (screen - toolStart).sqrMagnitude >= radius * radius && TryGetWorld(screen, out point);
        var equipment = hasWorld ? EquipmentAt(point) : null;
        if (!CanUseEquipment(equipment)) equipment = null;
        if (HighlightedEquipment != equipment)
        {
            if (HighlightedEquipment != null) HighlightedEquipment.HighLight(1f);
            HighlightedEquipment = equipment;
            if (equipment != null) equipment.HighLight(1.55f);
        }
        bool valid = hasWorld && CanDropAt(point, equipment);
        dropMarker.gameObject.SetActive(valid);
        if (valid) PositionHud(dropMarker, screen);
    }

    public bool EndTool(int id, Vector2 screen)
    {
        if (toolPointer != id) return false;
        Vector2 point = default;
        int radius = RetinaPointerInput.TapRadius;
        bool withinTap = (screen - toolStart).sqrMagnitude < radius * radius;
        bool canInteract = CanInteract() && !IsTouchCanceled(id);
        if (canInteract && withinTap && !reselectingTool)
        {
            toolPointer = null;
            toolSelected = true;
            dropMarker.gameObject.SetActive(false);
            return false;
        }

        bool canDrop = canInteract && !withinTap && TryGetWorld(screen, out point);
        return FinishDrop(canDrop, point);
    }

    private bool FinishDrop(bool canDrop, Vector2 point)
    {
        bool applied = canDrop && ApplyDrop(point);
        ClearTool();
        LastDropApplied = applied;
        if (canDrop && CanInteract())
        {
            feedbackText.text = applied ? "已应用" : "此处不可用";
            feedback.gameObject.SetActive(true);
            feedbackUntil = Time.unscaledTime + 0.85f;
        }
        return applied;
    }

    public void CancelTool(int id)
    {
        if (toolPointer == id) ClearTool();
    }

    private void ClearTool()
    {
        toolPointer = null;
        toolSelected = false;
        reselectingTool = false;
        hoverItem = null;
        zenTool = null;
        feedbackUntil = 0f;
        if (HighlightedEquipment != null) HighlightedEquipment.HighLight(1f);
        HighlightedEquipment = null;
        if (feedback != null) feedback.gameObject.SetActive(false);
        if (dropMarker != null) dropMarker.gameObject.SetActive(false);
    }

    public void CancelInput()
    {
        ViewCamera?.CancelPointers();
        worldTapPointer = null;
        ClearTool();
        if (owner is GardenUI ui) ui.CancelCarriedPlant();
    }

    private bool InViewport(Vector2 screen)
    {
        Rect safe = IOSDisplayAdapter.SafeArea;
        if (cameraView == null || !cameraView.pixelRect.Contains(screen)
            || (safe.width > 0 && safe.height > 0 && !safe.Contains(screen))) return false;
        if (hoverInterface == null || hoverInterface.PlayArea == null) return true;
        var canvas = hoverInterface.GetComponentInParent<Canvas>();
        Camera eventCamera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.rootCanvas.worldCamera : null;
        return RectTransformUtility.RectangleContainsScreenPoint(hoverInterface.PlayArea, screen, eventCamera);
    }

    private bool TryGetWorld(Vector2 screen, out Vector2 position)
    {
        position = default;
        if (!InViewport(screen) || OverControl(screen)) return false;
        position = cameraView.ScreenToWorldPoint(screen);
        Bounds bounds = ViewCamera.WorldBounds;
        return position.x >= bounds.min.x && position.x <= bounds.max.x
            && position.y >= bounds.min.y && position.y <= bounds.max.y;
    }

    private bool OverControl(Vector2 screen)
    {
        if (EventSystem.current == null) return false;
        hits.Clear();
        raycastProbe ??= new PointerEventData(EventSystem.current);
        raycastProbe.position = screen;
        EventSystem.current.RaycastAll(raycastProbe, hits);
        foreach (var hit in hits)
        {
            if (hit.gameObject == null || !(hit.module is GraphicRaycaster)) continue;
            if (hit.gameObject.GetComponentInParent<Selectable>() != null
                || hit.gameObject.GetComponentInParent<TheButton>() != null
                || hit.gameObject.GetComponentInParent<GardenToolTouch>() != null
                || hit.gameObject.GetComponentInParent<ScrollRect>() != null) return true;
        }
        return false;
    }

    private GardenEquipment EquipmentAt(Vector2 point)
    {
        if (BigGarden == null) return null;
        foreach (var equipment in BigGarden.equipments.Values)
            if (equipment != null && (point - (Vector2)equipment.transform.position).sqrMagnitude <= TargetRadius * TargetRadius)
                return equipment;
        return null;
    }

    private PotView PotAt(Vector2 point)
    {
        PotView closest = null;
        float bestDistance = TargetRadius * TargetRadius;
        foreach (var pot in pots)
        {
            if (pot.root == null) continue;
            float distance = (point - (Vector2)pot.root.transform.position).sqrMagnitude;
            if (distance > bestDistance) continue;
            bestDistance = distance;
            closest = pot;
        }
        return closest;
    }

    private bool CanDropAt(Vector2 point, GardenEquipment equipment)
    {
        if (CanUseEquipment(equipment)) return true;
        if (scene == GardenTouchScene.Hover && tool == GardenTouchTool.Inventory) return CanPlaceHover(point);
        if (scene == GardenTouchScene.Big)
        {
            var cell = BigGarden?.tilemap == null ? default : BigGarden.tilemap.WorldToCell(point);
            if (tool == GardenTouchTool.FishRod) return BigGarden?.waterBox != null && BigGarden.waterBox.HasTile(cell);
            if (tool == GardenTouchTool.Inventory) return CanPlantBagCard(cell);
            if (tool <= GardenTouchTool.Phonograph) return CanCareForBigPlant(BigGarden?.GetPlant(cell.x, cell.y));
        }
        var pot = PotAt(point);
        if (scene == GardenTouchScene.Zen)
            return zenTool != null && pot?.root != null && pot.root.TryGetComponent<GardenPlant>(out var plant)
                && zenTool.CanUseOn(plant);
        return pot != null && tool == GardenTouchTool.Shovel;
    }

    private bool ApplyDrop(Vector2 point)
    {
        var equipment = EquipmentAt(point);
        if (!CanDropAt(point, equipment)) return false;
        if (CanUseEquipment(equipment))
        {
            equipment.UseTool();
            return true;
        }
        if (tool == GardenTouchTool.FishRod)
        {
            if (fishRod == null)
            {
                var prefab = Resources.Load<GameObject>("garden/biggarden/fishrod/FishRodPrefab");
                if (prefab == null) return false;
                fishRod = Instantiate(prefab, WorldRoot.transform);
            }
            fishRod.transform.position = point;
            return true;
        }
        if (tool == GardenTouchTool.Inventory)
            return scene == GardenTouchScene.Hover ? PlaceHover(point) : PlantBagCard(point);
        if (scene == GardenTouchScene.Big && tool <= GardenTouchTool.Phonograph)
        {
            var cell = BigGarden.tilemap.WorldToCell(point);
            var target = BigGarden.GetPlant(cell.x, cell.y);
            if (!CanCareForBigPlant(target)) return false;
            target.Cultivated((ToolType)tool);
            return true;
        }
        var pot = PotAt(point);
        if (pot == null) return false;
        if (scene == GardenTouchScene.Zen)
        {
            if (!pot.root.TryGetComponent<GardenPlant>(out var plant)) return false;
            zenTool.Use(plant, point);
            return true;
        }
        if (tool == GardenTouchTool.Shovel)
        {
            if (pot.hoverPot != null)
            {
                var run = hoverManager.Run;
                run.pots.Remove(pot.hoverPot);
                run.plants.RemoveAll(plant => plant != null && plant.thePlantColumn == pot.hoverPot.column && plant.thePlantRow == pot.hoverPot.row);
                hoverManager.SaveLocalProgress();
            }
            if (scene == GardenTouchScene.Big && BigGarden?.tilemap != null)
            {
                var cell = BigGarden.tilemap.WorldToCell(pot.root.transform.position);
                bigData.plants.RemoveAll(plant => plant != null && plant.thePlantColumn == cell.x && plant.thePlantRow == cell.y);
                bigDirty = true;
                SaveBigGarden();
            }
            pot.root.SetActive(false);
            Destroy(pot.root);
            pots.Remove(pot);
        }
        return true;
    }

    private bool CanUseEquipment(GardenEquipment equipment) => equipment != null && equipment.data != null
        && (int)tool == (int)equipment.data.theEquipmentType && (int)tool <= (int)GardenTouchTool.Phonograph;

    private bool CanCareForBigPlant(BigGardenPlant plant) => plant != null && !plant.satisfied
        && (ToolType)tool == plant.needTool && DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= plant.nextTime;

    private bool CanPlantBagCard(Vector3Int tile)
    {
        if (bagCard == null || bagCard.inGraden || BigGarden == null || bigData == null) return false;
        bool terrain = TypeMgr.IsWaterPlant(bagCard.thePlantType)
            ? BigGarden.IsWaterBox(tile) : BigGarden.freeBox != null && BigGarden.freeBox.HasTile(tile);
        return terrain && BigGarden.GetPlant(tile.x, tile.y) == null && BigGarden.GetGardenEquipment(tile.x, tile.y) == null
            && !bigData.plants.Exists(plant => plant != null && plant.thePlantColumn == tile.x && plant.thePlantRow == tile.y);
    }

    private bool PlantBagCard(Vector2 world)
    {
        if (BigGarden?.tilemap == null) return false;
        var tile = BigGarden.tilemap.WorldToCell(world);
        if (!CanPlantBagCard(tile) || !BigGarden.TryPlaceGardenCard(bagCard, tile.x, tile.y)) return false;
        SelectBagCard(null);
        return true;
    }

    private Vector2Int HoverCell(Vector2 point)
    {
        Bounds bounds = ViewCamera.WorldBounds;
        return new Vector2Int(
            Mathf.Clamp(Mathf.FloorToInt((point.x - bounds.min.x) / bounds.size.x * HoverColumns), 0, HoverColumns - 1),
            Mathf.Clamp(Mathf.FloorToInt((point.y - bounds.min.y) / bounds.size.y * HoverRows), 0, HoverRows - 1));
    }

    private Vector2 HoverCellCenter(int column, int row)
    {
        Bounds bounds = ViewCamera.WorldBounds;
        return new Vector2(bounds.min.x + (column + 0.5f) / HoverColumns * bounds.size.x,
            bounds.min.y + (row + 0.5f) / HoverRows * bounds.size.y);
    }

    private bool CanPlaceHover(Vector2 point)
    {
        if (hoverItem == null || hoverManager == null) return false;
        var cell = HoverCell(point);
        var run = hoverManager.Run;
        bool hasPot = run.pots.Exists(pot => pot != null && pot.column == cell.x && pot.row == cell.y);
        return hoverItem.Tool != null && hoverItem.Tool.tool == HoverGardenTool.Pot && !hasPot
            || hoverItem.PlantCard != null && hasPot && !run.plants.Exists(
                plant => plant != null && plant.thePlantColumn == cell.x && plant.thePlantRow == cell.y);
    }

    private bool PlaceHover(Vector2 point)
    {
        var cell = HoverCell(point);
        var run = hoverManager.Run;
        if (hoverItem.Tool != null)
        {
            if (!run.tools.Remove(hoverItem.Tool)) return false;
            var pot = new HoverGardenPotData { column = cell.x, row = cell.y, quality = hoverItem.Tool.quality };
            run.pots.Add(pot);
            SpawnPot(HoverCellCenter(pot.column, pot.row), "garden/GardenPot", hoverPot: pot);
        }
        else
        {
            var card = hoverItem.PlantCard;
            if (card == null || !run.inventory.Remove(card)) return false;
            run.plants.Add(new SavePlantData { thePlantColumn = cell.x, thePlantRow = cell.y, thePlantType = card.plant,
                hoverGardenPlant = new HoverGardenPlantData { kind = card.kind, quality = card.quality } });
            var pot = pots.Find(view => view.hoverPot != null && view.hoverPot.column == cell.x && view.hoverPot.row == cell.y);
            if (pot != null) AddPlantPreview(pot.root, card.plant);
        }
        hoverManager.SaveLocalProgress();
        RefreshHoverSlots();
        return true;
    }

    private void PositionHud(RectTransform target, Vector2 screen)
    {
        if (!(target.parent is RectTransform parent)) return;
        var canvas = GetComponentInParent<Canvas>();
        Camera eventCamera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.rootCanvas.worldCamera : null;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, eventCamera, out var local))
            target.anchoredPosition = local - parent.rect.min;
    }

    private static string ZenToolName(GardenToolType type) => type switch
    {
        GardenToolType.WateringCan => ToolName(GardenTouchTool.Water),
        GardenToolType.Fertilizer => ToolName(GardenTouchTool.Fertilizer),
        GardenToolType.BugSpray => ToolName(GardenTouchTool.BugSpray),
        GardenToolType.Phonograph => ToolName(GardenTouchTool.Phonograph),
        GardenToolType.Glove => "手套",
        GardenToolType.MoneySign => "出售",
        GardenToolType.WheelBarrow => "小推车",
        GardenToolType.Magnifier => "放大镜",
        _ => string.Empty
    };

    private static string ToolName(GardenTouchTool action) => action switch
    {
        GardenTouchTool.Water => "水壶",
        GardenTouchTool.Fertilizer => "肥料",
        GardenTouchTool.BugSpray => "杀虫剂",
        GardenTouchTool.Phonograph => "留声机",
        GardenTouchTool.Shovel => "铲子",
        GardenTouchTool.FishRod => "鱼竿",
        _ => "放置物品",
    };

    private static bool IsTouchCanceled(int id)
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            var touch = Input.GetTouch(i);
            if (touch.fingerId == id && touch.phase == TouchPhase.Canceled) return true;
        }
        return false;
    }

    internal void FlushBigGarden() => SaveBigGarden();

    private void SaveBigGarden()
    {
        if (bigData == null || BigGarden == null) return;
        if (BigGarden.player != null && bigData.playerPosition != (Vector2)BigGarden.player.transform.position)
        {
            bigData.playerPosition = BigGarden.player.transform.position;
            bigDirty = true;
        }
        if (bigDirty && saves.SaveBigGarden(bigData)) bigDirty = false;
    }

    public bool TryPlantBagCardAtWorld(Vector2 world) => PlantBagCard(world);

    private int? worldTapPointer;
    private Vector2 worldTapOrigin;

    private void BeginWorldTap(int pointer, Vector2 screen)
    {
        if (!IsDraggingTool && (TryGetWorld(screen, out _) || (toolSelected && !OverControl(screen))))
        {
            worldTapPointer = pointer;
            worldTapOrigin = screen;
        }
        BeginCameraPointer(pointer, screen);
    }

    private void MoveWorldTap(int pointer, Vector2 screen)
    {
        int radius = RetinaPointerInput.TapRadius;
        if (worldTapPointer == pointer && (screen - worldTapOrigin).sqrMagnitude > radius * radius)
            worldTapPointer = null;
        ViewCamera.MovePointer(pointer, screen);
    }

    private void EndWorldTap(int pointer, Vector2 screen, bool commit)
    {
        bool isTap = commit && worldTapPointer == pointer && !ViewCamera.SuppressesPlantTap;
        if (worldTapPointer == pointer) worldTapPointer = null;
        ViewCamera.EndPointer(pointer);
        int radius = RetinaPointerInput.TapRadius;
        if (!isTap || (screen - worldTapOrigin).sqrMagnitude > radius * radius) return;
        if (!TryGetWorld(screen, out var world))
        {
            if (toolSelected && !OverControl(screen)) ClearTool();
            return;
        }
        if (toolSelected)
            FinishDrop(true, world);
        else if (owner is GardenUI ui)
        {
            if (ui.plantOnGlove != null)
            {
                foreach (var hit in Physics2D.RaycastAll(world, Vector2.zero))
                {
                    if (hit.collider == null || !hit.collider.TryGetComponent<GardenPlant>(out var target)) continue;
                    if (target != ui.plantOnGlove && target.data != null && ui.plantOnGlove.data != null
                        && (target.data.growStage < 2 || ui.plantOnGlove.data.growStage < 2))
                    {
                        InGameText.Instance?.ShowText("两株植物都成熟后才能融合", 2.5f, -400f);
                        ui.CancelCarriedPlant();
                        return;
                    }
                    break;
                }
            }
            ui.HandleWorldClick(world);
        }
        else if (scene == GardenTouchScene.Big && bagCard != null)
            TryPlantBagCardAtWorld(world);
    }

    private void Update()
    {
        if (!CanInteract()) { CancelInput(); return; }
        if (feedbackUntil > 0 && Time.unscaledTime >= feedbackUntil)
        {
            feedback.gameObject.SetActive(false);
            feedbackUntil = 0;
        }
        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) CancelInput();
        if (IsDraggingTool && IsTouchCanceled(toolPointer.Value)) ClearTool();
        if (Input.touchCount > 1) worldTapPointer = null;
        for (int i = 0; i < Input.touchCount; i++)
        {
            var touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Began)
            {
                if (Input.touchCount == 1) BeginWorldTap(touch.fingerId, touch.position);
                else BeginCameraPointer(touch.fingerId, touch.position);
            }
            else if (touch.phase == TouchPhase.Moved)
                MoveWorldTap(touch.fingerId, touch.position);
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                EndWorldTap(touch.fingerId, touch.position, touch.phase == TouchPhase.Ended && Input.touchCount == 1);
        }
        if (Input.touchCount != 0 || Application.isMobilePlatform) return;
        const int mouse = -1;
        if (Input.GetMouseButtonDown(0))
            BeginWorldTap(mouse, Input.mousePosition);
        else if (Input.GetMouseButton(0))
            MoveWorldTap(mouse, Input.mousePosition);
        else if (Input.GetMouseButtonUp(0))
            EndWorldTap(mouse, Input.mousePosition, true);
        float wheel = Input.mouseScrollDelta.y;
        if (Mathf.Abs(wheel) > 0.01f && !IsDraggingTool && InViewport(Input.mousePosition) && !OverControl(Input.mousePosition))
            ViewCamera.ZoomAt(Mathf.Pow(1.15f, wheel), Input.mousePosition);
    }

    private void OnEnable()
    {
        UIModalInput.WorldInputBlocked += OnModalOpened;
        if (hoverArtwork != null) hoverArtwork.gameObject.SetActive(true);
        if (hoverGround != null) hoverGround.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= OnModalOpened;
        CancelInput();
        if (hoverArtwork != null) hoverArtwork.gameObject.SetActive(false);
        if (hoverGround != null) hoverGround.gameObject.SetActive(false);
    }

    private void OnModalOpened()
    {
        if (!CanInteract()) CancelInput();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused) return;
        CancelInput();
        SaveBigGarden();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelInput();
    }

    private void OnDestroy() => CloseScene();
    private void CloseScene()
    {
        if (closing) return;
        closing = true;
        CancelInput();
        SaveBigGarden();
        if (Garden.Instance == BigGarden) Garden.Instance = null;
        if (WorldRoot != null)
        {
            WorldRoot.SetActive(false);
            if (Application.isPlaying) Destroy(WorldRoot);
            else DestroyImmediate(WorldRoot);
        }
        if (Current == this) Current = null;
        if (cameraView != null)
        {
            cameraView.transform.position = previousCameraPosition;
            cameraView.orthographicSize = previousCameraSize;
            cameraView.backgroundColor = previousCameraBackground;
            cameraView.orthographic = previousOrthographic;
        }
        if (previousGardenCamera != null) previousGardenCamera.enabled = previousGardenCameraEnabled;
    }
}
