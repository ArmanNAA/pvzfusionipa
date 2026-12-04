using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

public class HoverGardenManager : MonoBehaviour
{
    public static HoverGardenManager Instance;
    private static HoverGardenRunData preparedRun;
    private static HoverGardenRunData restartRun;
    private HoverGardenRunData pendingRestartRun;
    private bool restarting;
    private readonly List<HoverGardenEnemy> enemies = new List<HoverGardenEnemy>();
    private readonly Dictionary<Zombie, HoverGardenEnemy> enemyLookup = new Dictionary<Zombie, HoverGardenEnemy>();
    private PrizeMgr victoryTrophy;
    private HoverGardenSpawnData activeSpawn;
    public HoverGardenRunData Run;
    private Board board;
    private EvolutionModeSaves localSaves;
    private readonly List<HoverGardenPlant> plants = new List<HoverGardenPlant>();
    private readonly List<HoverGardenCard> cards = new List<HoverGardenCard>();
    private readonly Dictionary<HoverGardenPotData, Plant> potPlants = new Dictionary<HoverGardenPotData, Plant>();
    private readonly List<PlantType>[,] productionPools = new List<PlantType>[3, 4];
    private object focusCandidate;
    private float focusTime;
    private bool entered;
    private bool restoring;
    private bool windowFocused = true;
    private readonly Dictionary<HoverGardenKind, SpecialCard> explorationCards = new Dictionary<HoverGardenKind, SpecialCard>();
    private readonly Dictionary<HoverGardenPlant, WorkView> workFeedback = new Dictionary<HoverGardenPlant, WorkView>();
    private readonly Vector3[] feedbackDockCorners;
    private float feedbackLabelTimer;
    private RectTransform visualRoot;
    private Canvas interfaceCanvas;
    private HoverGardenInterface interfaceMenu;
    private HoverGardenPanel panelMenu;
    private List<BaseMenu> interfaceGroup = new List<BaseMenu>();
    private List<BaseMenu> panelGroup = new List<BaseMenu>();
    private RectTransform toolDock;
    private RectTransform recycleArea;
    private RectTransform visualPanel;
    private TextMeshProUGUI dockHint;
    private TheButton upgradeToolButton;
    private TextMeshProUGUI upgradeToolLabel;
    private Image dragGhost;
    private Image dropHighlight;
    private HoverGardenDragItem dragItem;
    private HoverGardenToolData selectedTool;
    private HoverGardenCard selectedReader;
    private HoverGardenPotData selectedPot;
    private readonly Dictionary<HoverGardenCard, HoverGardenDragItem> readerBadges = new Dictionary<HoverGardenCard, HoverGardenDragItem>();
    private readonly Dictionary<HoverGardenPotData, HoverGardenDragItem> potBadges = new Dictionary<HoverGardenPotData, HoverGardenDragItem>();
    private readonly Dictionary<HoverGardenPlant, Indicator> coffeeIndicators = new Dictionary<HoverGardenPlant, Indicator>();
    private readonly Dictionary<HoverGardenPlant, Indicator> nurseryIndicators = new Dictionary<HoverGardenPlant, Indicator>();
    private bool dockPlants;
    private int dockPage;
    private int dockSignature;
    private int consumeInputFrame;
    private float interfaceTimer;
    private float panelPreviousScale;
    private GameStatus panelPreviousStatus;
    private int shopTab;
    private HoverGardenCardData heldInventoryPlant;
    private HoverGardenToolData heldInventoryPot;
    private int? heldPlacementFinger;
    private Vector2 heldPlacementStart;
    private bool blacklistPage;
    private int blacklistAddPage;
    private int blacklistRemovePage;
    private HoverGardenPlant inspectedPlant;
    private readonly Dictionary<HoverGardenPlant, Indicator> qualityIndicators = new Dictionary<HoverGardenPlant, Indicator>();
    private readonly Vector3[] qualityPotCorners;
    private float researchDamageContribution;
    private TravelData researchTravelData;
    private TravelMgr researchTravel;
    private TextMeshProUGUI hud;
    private float hudTimer;
    private readonly Dictionary<string, CoinSun> sunViews = new Dictionary<string, CoinSun>();
    private readonly Vector3[] refundDockCorners;

    public int ActiveRows => OpenRows().Count;
    public string CheckpointLabel => "开局记录点";
    public float CoffeeDuration
    {
        get
        {
            var cfg = HoverGardenConfig.Instance;
            float baseDur = cfg != null && cfg.coffeeDuration > 0f ? cfg.coffeeDuration : 12f;
            float step = cfg != null ? cfg.researchCoffeeSeconds : 0f;
            return Mathf.Max(1f, baseDur + ResearchLevel(HoverGardenResearch.CoffeeDuration) * step);
        }
    }
    public HoverGardenConfig Config => HoverGardenConfig.Instance;
    public HoverGardenCard FocusedCard { get; private set; }
    public HoverGardenPlant FocusedPlant { get; private set; }
    public bool HasHeldPlacement => heldInventoryPlant != null || heldInventoryPot != null;
    public bool HasOpenPanel => IsGardenMenuActive(panelMenu);
    private Camera InterfaceCamera
    {
        get
        {
            if (interfaceCanvas != null && interfaceCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                return interfaceCanvas.worldCamera;
            return Camera.main;
        }
    }
    public int InventoryLimit => HoverGardenConfig.Instance != null && HoverGardenConfig.Instance.inventoryLimit > 0 ? HoverGardenConfig.Instance.inventoryLimit : 18;
    public static bool IsLevel => Instance != null && Instance.board != null;
    public float ManualWorkSpeed => Mathf.Max(0f, (Config != null ? Config.manualWorkSpeed : 0.25f)
        * (1f + ResearchLevel(HoverGardenResearch.Hover) * (Config != null ? Config.researchHoverStep : 0f)));
    public IReadOnlyList<HoverGardenPlant> Plants => plants;

    public HoverGardenManager()
    {
    }
    private void ArrangeGardenCards(InGameUIMgr hud)
    {
        var packets = cards.Where(card => card != null && card.Card != null)
            .OrderBy(card => card.Data.kind).ThenBy(card => card.Data.quality)
            .Select(card => card.Card)
            .Concat(explorationCards.OrderBy(entry => entry.Key).Select(entry => (CardUI)entry.Value))
            .ToList();

        int packetIndex = 0;
        Array.Clear(hud.cardOnBank, 0, hud.cardOnBank.Length);
        for (int slot = 0; slot < hud.cardOnBank.Length && slot < hud.seed.Length && packetIndex < packets.Count; slot++)
        {
            if (hud.seed[slot] == null) continue;
            var packet = packets[packetIndex++];
            hud.cardOnBank[slot] = packet.gameObject;
            packet.theNumberInCardSort = slot;
            if (hud.UsesAuthoredHud)
                InGameUIMgr.CenterAuthoredCard(packet.gameObject, hud.seed[slot].transform);
            else
            {
                packet.transform.SetParent(hud.seed[slot].transform, false);
                if (packet.transform is RectTransform rect) rect.anchoredPosition = Vector2.zero;
            }
        }

        if (hud.TryGetComponent<InGameUI>(out var ui))
        {
            ui.CardSlotManager.SynchronizeCards(packets.GetRange(0, packetIndex));
            foreach (var packet in packets) ui.cards.Add(packet);
        }
    }
    private void Awake()
    {
        Instance = this;
        board = GetComponent<Board>();
        windowFocused = Application.isFocused;
        if (board != null && restartRun != null)
        {
            pendingRestartRun = restartRun;
            restartRun = null;
        }
    }

    public HoverGardenRunData LoadLocalProgress()
    {
        if (localSaves != null) return Run;
        localSaves = EvolutionModeSaves.Current;
        var suppliedRun = pendingRestartRun ?? preparedRun;
        pendingRestartRun = null;
        preparedRun = null;
        if (suppliedRun != null)
        {
            Run = suppliedRun;
        }
        else
        {
            Run = localSaves.LoadHoverGarden(out var source);
            if (source == JsonSaveSource.Missing || source == JsonSaveSource.DefaultAfterCorruption)
            {
                InitializeNewRun(Run);
            }
        }
        Run.Normalize();
        return Run;
    }

    private void InitializeNewRun(HoverGardenRunData run)
    {
        var id = Guid.NewGuid();
        run.runId = id.ToString("N");
        run.randomSeed = id.GetHashCode();
        if (Config == null) return;
        run.health = Config.baseHealth;
        run.totalSun = Config.startingSun;
    }

    public bool SaveLocalProgress()
    {
        if (localSaves == null || Run == null || restoring || restarting) return false;
        CaptureRun();
        return localSaves.SaveHoverGarden(Run);
    }
    public bool BeginVisualDrag(HoverGardenDragItem item, Vector2 screenPosition)
    {
        if (item == null || HasOpenPanel) return false;
        dragItem = item;
        item.Dragged = true;
        CloseVisualPanel();
        ClearFocus();
        CancelHeldPlacement(false);
        if (dragGhost != null)
        {
            dragGhost.sprite = item.Icon != null ? item.Icon.sprite : null;
            dragGhost.gameObject.SetActive(dragGhost.sprite != null);
            PlaceAtScreen(dragGhost.rectTransform, screenPosition);
        }
        return true;
    }
    private void BindDragItem(HoverGardenDragItem view, int quality, Sprite sprite, string label)
    {
        if (view == null) return;
        if (view.Icon != null) { view.Icon.sprite = sprite; view.Icon.enabled = sprite != null; }
        if (view.State != null) view.State.text = label ?? string.Empty;
        if (view.QualityNumber != null) view.QualityNumber.text = quality > 0 ? quality.ToString() : string.Empty;
        var cfg = HoverGardenConfig.Instance;
        if (view.QualityFrame != null && cfg?.qualityColors != null && quality > 0)
        {
            int idx = Mathf.Clamp(quality - 1, 0, cfg.qualityColors.Length - 1);
            view.QualityFrame.color = cfg.qualityColors[idx];
        }
    }
    private void BindInventoryPanel()
    {
        if (panelMenu == null) return;
        if (panelMenu.BlacklistAddButtons != null)
        {
            for (int i = 0; i < panelMenu.BlacklistAddButtons.Length; i++)
            {
                int idx = i;
                BindVisualButton(panelMenu.BlacklistAddButtons[i], () =>
                {
                    var list = BlacklistCandidates();
                    int pos = blacklistAddPage * panelMenu.BlacklistAddButtons.Length + idx;
                    if (pos < list.Count) SetPlantBlacklisted(list[pos], true);
                });
            }
        }
        if (panelMenu.BlacklistRemoveButtons != null)
        {
            for (int i = 0; i < panelMenu.BlacklistRemoveButtons.Length; i++)
            {
                int idx = i;
                BindVisualButton(panelMenu.BlacklistRemoveButtons[i], () =>
                {
                    var list = Run?.plantBlacklist;
                    int pos = blacklistRemovePage * panelMenu.BlacklistRemoveButtons.Length + idx;
                    if (list != null && pos < list.Count) SetPlantBlacklisted(list[pos], false);
                });
            }
        }
    }
    private void BindPanelEvents()
    {
        BindInventoryPanel();
        if (panelMenu == null) return;
        BindVisualButton(panelMenu.EmergencyButton, () => { UseEmergency(); CloseVisualPanel(); });
        BindVisualButton(panelMenu.UpgradePlantButton, () =>
        {
            if (inspectedPlant?.Data != null && inspectedPlant.Data.quality < 5)
            {
                int cost = ToolPrice(HoverGardenTool.Pot, inspectedPlant.Data.quality + 1);
                if (SpendSun(cost)) { inspectedPlant.Data.quality++; inspectedPlant.RefreshStats(); RefreshPanelState(); }
            }
        });
        BindVisualButton(panelMenu.RemovePlantButton, () => { if (inspectedPlant != null) ConfirmVisualRemove(inspectedPlant); });
        BindVisualButton(panelMenu.KeepPlantButton, () => ShowVisualPanel(panelMenu.PlantInspector));
        BindVisualButton(panelMenu.ConfirmRemoveButton, () =>
        {
            if (inspectedPlant != null)
            {
                inspectedPlant.RefundShovel();
                if (inspectedPlant.Plant != null) inspectedPlant.Plant.Die();
                CloseVisualPanel();
            }
        });
    }
    internal void BindExistingShop(HoverGardenInterface view)
    {
        if (view == null) return;
        interfaceMenu = view;
        interfaceCanvas = view.GetComponentInParent<Canvas>();
        BindSidebarShop();
        RefreshSidebarShop();
    }

    private HoverGardenInterface boundSidebar;

    private void BindSidebarShop()
    {
        if (interfaceMenu == null || boundSidebar == interfaceMenu) return;
        boundSidebar = interfaceMenu;
        if (interfaceMenu?.ShopTabs != null)
        {
            for (int i = 0; i < interfaceMenu.ShopTabs.Length; i++)
            {
                int t = i;
                BindVisualButton(interfaceMenu.ShopTabs[i], () => ShowSidebarShop(t));
            }
        }
        var allProducts = (interfaceMenu?.Products ?? Array.Empty<HoverGardenPanel.Product>())
            .Concat(interfaceMenu?.SpecialProducts ?? Array.Empty<HoverGardenPanel.Product>());
        foreach (var p in allProducts)
        {
            if (p == null) continue;
            var prod = p;
            BindVisualButton(prod.Button, () =>
            {
                if (BuyTool(prod.Tool, prod.Quality)) RefreshSidebarShop();
            });
        }
    }
    private void BindVisualButton(TheButton button, UnityAction action)
    {
        if (button == null || action == null) return;
        button.theEvent ??= new UnityEvent();
        button.theEvent.RemoveListener(action);
        button.theEvent.AddListener(action);
    }
    private void BindVisualInterface()
    {
        if (interfaceMenu == null)
        {
            var pf = Resources.Load<GameObject>("ui/prefabs/HoverGardenInterface");
            if (pf != null)
            {
                var parent = GameAPP.canvasUp != null ? GameAPP.canvasUp.transform : null;
                var go = parent != null ? Instantiate(pf, parent, false) : Instantiate(pf);
                interfaceMenu = go.GetComponent<HoverGardenInterface>();
                interfaceCanvas = go.GetComponentInParent<Canvas>();
            }
        }
        if (interfaceMenu != null)
        {
            interfaceMenu.Bind(this);
            toolDock = interfaceMenu.ToolDock;
            recycleArea = interfaceMenu.RecycleArea;
            dragGhost = interfaceMenu.DragGhost;
            dockHint = interfaceMenu.DockHint;
            upgradeToolButton = interfaceMenu.UpgradeButton;
            upgradeToolLabel = interfaceMenu.UpgradeLabel;
            BindVisualButton(interfaceMenu.ShopButton, ShowShop);
            BindVisualButton(interfaceMenu.ResearchButton, OpenResearch);
            BindVisualButton(interfaceMenu.ToolsButton, () => SetDockTab(false));
            BindVisualButton(interfaceMenu.PlantsButton, () => SetDockTab(true));
            BindVisualButton(interfaceMenu.PreviousButton, () => ChangeDockPage(-1));
            BindVisualButton(interfaceMenu.NextButton, () => ChangeDockPage(1));
            BindVisualButton(interfaceMenu.UpgradeButton, UpgradeSelectedTool);
            BindVisualButton(interfaceMenu.SellInventoryButton, SellInventorySelection);
            BindVisualButton(interfaceMenu.BlacklistButton, OpenPlantBlacklist);
            BindVisualButton(interfaceMenu.HelpButton, ShowHelp);
            BindVisualButton(interfaceMenu.EmergencyButton, UseEmergency);
        }
        BindSidebarShop();
        RefreshDock();
    }
    private List<PlantType> BlacklistCandidates()
    {
        var set = new HashSet<PlantType>();
        BuildProductionPools();
        for (int plantClass = 0; plantClass < 4; plantClass++)
            set.UnionWith(productionPools[2, plantClass]);
        return set.OrderBy(type => (int)type).ToList();
    }
    public bool BlocksGardenInput(Vector2 screenPosition)
    {
        if (HasOpenPanel) return true;
        if (interfaceMenu != null && interfaceMenu.ShopSidebar != null && Inside(interfaceMenu.ShopSidebar, screenPosition)) return true;
        if (toolDock != null && Inside(toolDock, screenPosition)) return true;
        return false;
    }
    private void BuildCards()
    {
        if (Run == null || board == null || board.theInGameUI == null ||
            !board.theInGameUI.TryGetComponent<InGameUIMgr>(out var hud))
            return;

        EnsureKindSeeds(HoverGardenKind.Sun, PlantType.SunFlower);
        EnsureKindSeeds(HoverGardenKind.Nursery, PlantType.Marigold);

        // Let the native bank assign an available slot before the final arrangement.
        foreach (var action in explorationCards.Values)
        {
            if (action == null) continue;
            int slot = Array.IndexOf(hud.cardOnBank, action.gameObject);
            if (slot >= 0) hud.cardOnBank[slot] = null;
        }

        foreach (var data in Run.seeds.Where(seed => seed != null).OrderBy(seed => seed.kind).ThenBy(seed => seed.quality))
        {
            if (!HasPlayablePrefab(data.plant)) continue;
            var seed = cards.FirstOrDefault(card => card != null && card.Data == data);
            if (seed == null)
            {
                var packet = hud.CreateAndAddCard((int)data.plant, quick: true, reuseExisting: false);
                if (packet == null) continue;
                seed = packet.gameObject.AddComponent<HoverGardenCard>();
                seed.Bind(packet, data, this);
                var placedSeed = seed;
                packet.plantAction += plant =>
                {
                    if (plant == null || plant.board != board || Run == null) return;
                    // Mouse spends the bank packet's cost immediately after this callback.
                    Run.spentSun += packet.theSeedCost;
                    FinishCardPlanting(placedSeed, plant, data.kind, data.quality, packet.theSeedCost);
                };
                cards.Add(placedSeed);
            }
            seed.Tick(0f);
        }

        BuildExplorationCards();
        ArrangeGardenCards(hud);
    }

    private void EnsureKindSeeds(HoverGardenKind kind, PlantType defaultPlant)
    {
        int unlocked = UnlockedQuality(kind);
        for (int quality = 1; quality <= unlocked; quality++)
        {
            if (Run.seeds.Any(seed => seed != null && seed.kind == kind && seed.quality == quality)) continue;
            Run.seeds.Add(new HoverGardenCardData
            {
                id = Guid.NewGuid().ToString("N"), kind = kind, plant = defaultPlant, quality = quality
            });
        }
    }

    private void BuildExplorationCards()
    {
        foreach (var kind in new[] { HoverGardenKind.Sun, HoverGardenKind.Nursery })
        {
            if (!explorationCards.TryGetValue(kind, out var card) || card == null)
            {
                card = SpecialCard.GetCard(FunctionCardType.InfoCard);
                if (card == null) continue;
                card.name = kind == HoverGardenKind.Sun ? "产光探索" : "育种探索";
                card.theSeedType = kind == HoverGardenKind.Sun ? (int)PlantType.SunFlower : (int)PlantType.Marigold;
                card.preSelected = true;
                card.isSelected = true;
                card.onClickedThis = _ => TryExplore(kind);
                explorationCards[kind] = card;
            }
            int quality = UnlockedQuality(kind);
            card.theSeedCost = quality < 5 ? (Config?.Price(kind, quality + 1) ?? (quality + 1) * 100) : 0;
            card.disabled = quality >= 5;
            if (card.transform.Find("Text")?.GetComponent<TextMeshProUGUI>() is TextMeshProUGUI label)
                label.text = card.name;
            if (card.transform.Find("Cost")?.GetComponent<TextMeshProUGUI>() is TextMeshProUGUI cost)
                cost.text = quality >= 5 ? "已满级" : card.theSeedCost.ToString();
        }
    }

    private static bool HasPlayablePrefab(PlantType type)
    {
        return GameAPP.plantPrefab[(int)type] != null &&
            GameAPP.prePlantPrefab[(int)type] != null;
    }

    private void BuildProductionPools()
    {
        if (productionPools[0, 0] != null) return;
        for (int recipe = 0; recipe < 3; recipe++)
            for (int plantClass = 0; plantClass < 4; plantClass++)
                productionPools[recipe, plantClass] = new List<PlantType>();

        foreach (int id in GameAPP.plantPrefab.GetRegisteredIds())
        {
            var type = (PlantType)id;
            if (type == PlantType.SunFlower || type == PlantType.Marigold || TypeMgr.IsPot(id)
                || TypeMgr.IsWaterPlant(id) || TypeMgr.IsVirtualPlant(type))
                continue;
            if (!HasPlayablePrefab(type) || !GameAPP.plantPrefab[id].TryGetComponent<Plant>(out var plant)) continue;

            int plantClass = PlantClass(type);
            productionPools[2, plantClass].Add(type);
            if (plant is Shooter || plant is Attacker)
                productionPools[0, plantClass].Add(type);
            if (TypeMgr.IsNut(id))
                productionPools[1, plantClass].Add(type);
        }

        for (int recipe = 0; recipe < 2; recipe++)
            for (int plantClass = 0; plantClass < 4; plantClass++)
                if (productionPools[recipe, plantClass].Count == 0)
                    productionPools[recipe, plantClass].AddRange(productionPools[2, plantClass]);
    }
    public bool BuyResearch(HoverGardenResearch research)
    {
        if (Run == null) return false;
        int cost = ResearchCost(research);
        if (cost <= 0 || Run.researchPoints < cost) return false;
        Run.researchPoints -= cost;
        int count = Enum.GetValues(typeof(HoverGardenResearch)).Length;
        if (Run.researchLevels == null || Run.researchLevels.Length < count)
        {
            var next = new int[count];
            if (Run.researchLevels != null) Array.Copy(Run.researchLevels, next, Run.researchLevels.Length);
            Run.researchLevels = next;
        }
        Run.researchLevels[(int)research]++;
        SyncResearchDamage();
        RefreshPanelState();
        SaveLocalProgress();
        return true;
    }
    public bool BuyTool(HoverGardenTool tool, int quality)
    {
        if (Run == null || !IsToolUnlocked(tool)) return false;
        int q = Mathf.Clamp(quality, 1, 5);
        int price = ToolPrice(tool, q);
        if (!SpendSun(price)) return false;
        Run.tools ??= new List<HoverGardenToolData>();
        Run.tools.Add(new HoverGardenToolData
        {
            id = Guid.NewGuid().ToString("N"),
            tool = tool,
            quality = q
        });
        CancelHeldPlacement(true);
        RefreshDock();
        ClearVisualHint();
        RefreshSidebarShop();
        GameAPP.PlaySound(27);
        return true;
    }
    public bool CanAffordCard(HoverGardenCard card)
    {
        if (card == null || card.Data == null || Run == null) return false;
        var cfg = HoverGardenConfig.Instance;
        int cost = cfg != null ? cfg.Price(card.Data.kind, card.Data.quality) : 50;
        return (Run.totalSun - Run.spentSun) + 0.01f >= cost;
    }
    public void CancelHeldPlacement(bool clearMouse)
    {
        heldPlacementFinger = null;
        heldInventoryPlant = null;
        heldInventoryPot = null;
        if (clearMouse) Mouse.Instance?.ClearItemOnMouse(true);
        RefreshHeldItemColor();
        ClearVisualHint();
    }
    private void CancelTool()
    {
        CancelHeldPlacement(true);
    }
    public void CancelVisualDrag()
    {
        if (dragItem != null) dragItem.ReleaseDragCapture();
        dragItem = null;
        if (dragGhost != null) dragGhost.gameObject.SetActive(false);
        if (dropHighlight != null) dropHighlight.gameObject.SetActive(false);
        if (interfaceMenu?.AreaDropTarget != null) interfaceMenu.AreaDropTarget.gameObject.SetActive(false);
    }
    private bool CanInstallPot(HoverGardenToolData tool, int column, int row)
    {
        if (tool == null || tool.tool != HoverGardenTool.Pot || !IsOpenCell(column, row)) return false;
        var existing = Run?.pots?.FirstOrDefault(p => p != null && p.column == column && p.row == row);
        return existing == null || existing.quality < tool.quality;
    }
    public bool CanPlaceHeldItem(int column, int row)
    {
        if (!HasHeldPlacement || !IsOpenCell(column, row)) return false;
        if (heldInventoryPot != null) return CanInstallPot(heldInventoryPot, column, row);
        return heldInventoryPlant != null;
    }
    private bool CanUseEmergency()
    {
        if (Run == null) return false;
        var cfg = HoverGardenConfig.Instance;
        return Run.emergencies > 0 && (Run.totalSun - Run.spentSun) < (cfg != null ? cfg.EmergencyAmount : 100);
    }
    private bool CanUseStageTool(HoverGardenToolData item, int column, int row)
    {
        if (item == null || Run == null || !IsToolUnlocked(item.tool) || !IsOpenCell(column, row)) return false;
        int idx = (int)item.tool;
        if (Run.toolCooldowns != null && idx >= 0 && idx < Run.toolCooldowns.Length && Run.toolCooldowns[idx] > 0f) return false;
        if (item.tool == HoverGardenTool.HarvestFestival || item.tool == HoverGardenTool.StasisHourglass) return true;
        return ToolTargets(item, column, row).Count > 0;
    }
    public static HoverGardenRunData CaptureForSave()
    {
        if (Instance == null || Instance.Run == null) return null;
        Instance.CaptureRun();
        return CopyRun(Instance.Run);
    }
    private void CaptureRun()
    {
        if (!entered || board == null || board.createPlant == null) return;
        SyncMovedPots();
        CaptureSunDrops();
        Run.wave = board.theWave;
        Run.totalSun = board.theSun + Run.spentSun;
        Run.plants.Clear();
        foreach (var item in board.plantArray)
            if (item != null && item.TryGetComponent<Plant>(out var plant))
                Run.plants.Add(new SavePlantData(plant));
    }
    private void CaptureSunDrops()
    {
        if (Run?.sunDrops == null) return;
        foreach (var d in Run.sunDrops)
            if (d != null && sunViews.TryGetValue(d.id, out var cs) && cs != null)
                d.position = cs.transform.position;
    }
    private HoverGardenCard CardAtScreen(Vector2 screen)
    {
        var camera = Camera.main;
        foreach (var card in cards)
        {
            if (card == null || !card.gameObject.activeInHierarchy) continue;
            if (card.transform is RectTransform rect && card.GetComponentInParent<Canvas>() is Canvas canvas)
            {
                var eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera ?? camera;
                if (RectTransformUtility.RectangleContainsScreenPoint(rect, screen, eventCamera))
                    return card;
            }
            else if (card.Hitbox != null && M16WorldPointer.TryToWorld(camera, screen, 0f, out var world)
                && card.Hitbox.OverlapPoint(world))
                return card;
        }
        return null;
    }
    private bool CellAtScreen(Vector2 screen, out int column, out int row)
    {
        column = 0; row = 0;
        var cam = Camera.main;
        if (cam == null || !IOSDisplayAdapter.ContainsGameplayPoint(cam, screen)) return false;
        Vector2 world = cam.ScreenToWorldPoint(screen);
        var layout = board != null ? board.SceneLayout : null;
        if (layout != null)
            return layout.TryWorldToCell(world, out column, out row) && IsOpenCell(column, row);
        column = Lawnf.GetColumnFromX(world.x);
        row = Lawnf.GetRowFromY(world.y);
        return IsOpenCell(column, row);
    }
    private void ChangeDockPage(int delta)
    {
        RefreshDock();
    }
    public void ClearFocus()
    {
        if (FocusedCard != null) FocusedCard = null;
        if (FocusedPlant != null) FocusedPlant = null;
        focusCandidate = null;
        focusTime = 0f;
    }
    private void ClearResearchDamage()
    {
        if (researchDamageContribution > 0f && TravelMgr.Instance != null)
            TravelMgr.Instance.damageAmplification = Mathf.Max(0f, TravelMgr.Instance.damageAmplification - researchDamageContribution);
        researchDamageContribution = 0f;
    }
    public void ClearVisualHint()
    {
        if (dockHint == null) return;
        if (heldInventoryPlant != null)
            dockHint.text = string.Format("点击草坪种植，或点“出售选中”\n\n回收{0:N0}阳光", InventorySellPrice(heldInventoryPlant));
        else
            dockHint.text = string.Empty;
    }
    private void ClearVisualViews()
    {
        readerBadges.Clear();
        potBadges.Clear();
        coffeeIndicators.Clear();
        nurseryIndicators.Clear();
        qualityIndicators.Clear();
        workFeedback.Clear();
    }
    private void CloseVisualInterface()
    {
        CancelHeldPlacement(true);
        CloseVisualPanel();
        CancelVisualDrag();
        if (interfaceMenu != null)
        {
            Destroy(interfaceMenu.gameObject);
            interfaceMenu = null;
        }
        ClearVisualViews();
    }
    private void CloseVisualPanel()
    {
        if (panelMenu != null && panelMenu.gameObject.activeSelf)
        {
            panelMenu.gameObject.SetActive(false);
            Time.timeScale = panelPreviousScale > 0f ? panelPreviousScale : 1f;
        }
    }
    public float CoffeeSpeed(int quality)
    {
        var cfg = HoverGardenConfig.Instance;
        int idx = Mathf.Clamp(quality - 1, 0, 4);
        float baseSpd = cfg != null && cfg.coffeeSpeeds != null && idx < cfg.coffeeSpeeds.Length ? cfg.coffeeSpeeds[idx] : 1f;
        float step = cfg != null ? cfg.researchCoffeeStep : 0f;
        return 1f + (baseSpd - 1f) * (1f + ResearchLevel(HoverGardenResearch.CoffeeEfficiency) * step);
    }
    public void CollectGardenSun(string id)
    {
        if (string.IsNullOrEmpty(id) || Run == null) return;
        var drop = Run.sunDrops?.FirstOrDefault(s => s != null && s.id == id);
        if (drop != null)
        {
            Run.sunDrops.Remove(drop);
            GainSun(drop.amount);
        }
        sunViews.Remove(id);
    }
    public bool CollectVictoryTrophy(PrizeMgr trophy)
    {
        if (trophy == null || Run == null) return false;
        Run.phase = HoverGardenPhase.Victory;
        victoryTrophy = null;
        SaveLocalProgress();
        return true;
    }
    private void ConfirmVisualRemove(HoverGardenPlant plant)
    {
        if (plant == null || !OpenVisualPanel()) return;
        inspectedPlant = plant;
        ShowVisualPanel(panelMenu.RemovePlant);
        if (panelMenu.RemovalWarning != null && plant.Data != null)
        {
            int refund = HoverGardenConfig.Instance != null ? HoverGardenConfig.Instance.Refund(plant.Data.purchaseCost) : 25;
            panelMenu.RemovalWarning.text = string.Format("返还{0}阳光，花盆留在格子。\n\n这株植物未完成的生产与待入库成品将丢失。", refund);
        }
    }
    public SurvivalData CopyWaveCheckpoint(int id, string name)
    {
        if (SaveInfo.Instance == null) return null;
        var src = SaveInfo.Instance.GetSurvivalData(41, id);
        if (src == null) return null;
        var clone = JsonUtility.FromJson<SurvivalData>(JsonUtility.ToJson(src));
        if (!string.IsNullOrEmpty(name)) clone.name = name;
        SaveInfo.Instance.SaveSurvivalData(clone, 41, id);
        return clone;
    }
    private void CreateSunView(HoverGardenSunData data, int column = 0, int row = 2)
    {
        if (data == null || board == null || board != Board.Instance || CreateCoin.Instance == null) return;
        var cfg = HoverGardenConfig.Instance;
        int sunType = data.amount >= (cfg != null && cfg.largeSunThreshold > 0 ? cfg.largeSunThreshold : 50) ? 1 : 0;
        var go = CreateCoin.Instance.SetCoin(column, row, sunType, 0, data.position);
        if (go == null) return;

        var sun = go.GetComponent<CoinSun>() ?? go.AddComponent<CoinSun>();
        string id = data.id;
        sun.BindGardenDrop(board, data.amount, _ => CollectGardenSun(id));
        sunViews[id] = sun;
    }
    private void DamageBase(int damage = 1)
    {
        if (Run == null) return;
        Run.health = Mathf.Max(0, Run.health - Mathf.Max(1, damage));
        ClearFocus();
        CancelVisualDrag();
        if (Run.health > 0) Notice($"基地受伤，剩余 {Run.health} 点耐久");
        else FailRun();
    }
    private HoverGardenTool DragTool(HoverGardenDragItem item)
    {
        return item?.Tool != null ? item.Tool.tool : HoverGardenTool.Pot;
    }
    private void DropRecycledSun(int amount)
    {
        Vector3 world = Camera.main != null ? Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.25f, 10f)) : Vector3.zero;
        world.z = 0f;
        DropSunAt(world, amount, 2, 2);
    }
    public void DropSun(Plant source, int amount)
    {
        if (amount <= 0) return;
        Vector3 pos = source != null ? source.transform.position : Vector3.zero;
        int col = source != null ? source.thePlantColumn : 0;
        int row = source != null ? source.thePlantRow : 2;
        DropSunAt(pos, amount, col, row);
    }
    private void DropSunAt(Vector3 position, int amount, int column = 0, int row = 2)
    {
        if (Run == null || amount <= 0) return;
        var data = new HoverGardenSunData { id = Guid.NewGuid().ToString("N"), amount = amount, position = position };
        Run.sunDrops ??= new List<HoverGardenSunData>();
        Run.sunDrops.Add(data);
        CreateSunView(data, column, row);
        GameAPP.PlaySound(3);
    }
    private void DropVictoryTrophy()
    {
        if (Run == null || victoryTrophy != null || Run.phase == HoverGardenPhase.Victory) return;
        Run.phase = HoverGardenPhase.AwaitingTrophy;
        ClearFocus();
        CloseVisualPanel();
        CancelVisualDrag();
        victoryTrophy = Lawnf.SetAward(board, Vector2.zero, false, false);
    }
    public bool EndVisualDrag(Vector2 screenPosition)
    {
        if (dragItem == null) return false;
        var src = dragItem;
        bool handled = false;
        if (recycleArea != null && Inside(recycleArea, screenPosition))
            handled = RecycleVisualItem(src);
        else if (CardAtScreen(screenPosition) is HoverGardenCard card && src.Tool?.tool == HoverGardenTool.Reader)
            handled = InstallReader(src, card);
        else if (CellAtScreen(screenPosition, out int col, out int row))
        {
            if (src.PlantCard != null) handled = PlantFromDock(src.PlantCard, col, row);
            else if (src.Tool != null)
            {
                if (src.Tool.tool == HoverGardenTool.Pot) handled = InstallPot(src.Tool, col, row);
                else if (src.Tool.tool == HoverGardenTool.Coffee) handled = UseDockCoffee(src, col, row);
                else handled = UseStageTool(src.Tool, col, row);
            }
        }
        if (!handled) Notice("这里不能使用此物品\n\n物品已保留在原处，请重新拖动");
        CancelVisualDrag();
        return handled;
    }
    public void EnterRun()
    {
        if (entered) return;
        LoadLocalProgress();
        entered = true;
        if (board == null || board.createPlant == null) return;
        if (board.theInGameUI != null && board.theInGameUI.TryGetComponent<InGameUIMgr>(out var hud))
        {
            foreach (var packet in hud.cardOnBank.ToArray())
                if (packet != null) hud.RemoveCardFromBank(packet);
        }
        Run.pendingSpawns.RemoveAll(spawn => spawn == null);
        Run.pendingSpawns.Sort((left, right) => left.time.CompareTo(right.time));
        restoring = true;
        try
        {
            board.theWave = Run.wave;
            board.theSun = Mathf.RoundToInt(Mathf.Max(0f, Run.totalSun - Run.spentSun));
            foreach (var plant in Run.plants)
                if (plant != null) plant.SetPlant();
        }
        finally
        {
            restoring = false;
        }
        if (Run.phase == HoverGardenPhase.Starting)
        {
            Run.phase = HoverGardenPhase.Playing;
            StartRun();
        }
        else
        {
            ResumeRun();
            if (Run.phase == HoverGardenPhase.AwaitingTrophy)
                DropVictoryTrophy();
        }
    }
    private void FailRun()
    {
        if (Run != null) Run.phase = HoverGardenPhase.Failed;
        ClearFocus();
        CancelVisualDrag();
        Notice("基地耐久耗尽");
        UIMgr.EnterLoseMenu();
    }
    public void GainSun(int amount)
    {
        if (Run == null || amount <= 0) return;
        var cfg = HoverGardenConfig.Instance;
        int maxSun = cfg != null && cfg.maximumSun > 0 ? cfg.maximumSun : 99999;
        Run.totalSun = Mathf.Min(maxSun, Run.totalSun + amount);
        if (board != null) board.theSun = Mathf.RoundToInt(Mathf.Max(0f, Run.totalSun - Run.spentSun));
        if (cfg != null && cfg.victorySun > 0 && Run.phase == HoverGardenPhase.Playing && (Run.totalSun - Run.spentSun) >= cfg.victorySun)
            DropVictoryTrophy();
    }
    public bool HandleBreach(Zombie source = null)
    {
        if (Run == null) return true;
        var cfg = HoverGardenConfig.Instance;
        bool isGiant = source != null && cfg?.giantTypes != null && cfg.giantTypes.Contains((ZombieType)source.theZombieType);
        int dmg = isGiant ? (cfg != null ? cfg.giantBreachDamage : 5) : (cfg != null ? cfg.normalBreachDamage : 1);
        DamageBase(Mathf.Max(1, dmg));
        return Run.health <= 0;
    }
    private bool HasCheckpoint()
    {
        return SaveInfo.Instance != null && SaveInfo.Instance.GetSurvivalData(41, 0) != null;
    }
    public void HintVisualItem(HoverGardenDragItem item)
    {
        if (dockHint == null) return;
        if (item?.Tool != null)
            dockHint.text = SpecialToolDescription(item.Tool.tool, item.Tool.quality);
        else if (item?.PlantCard != null)
            dockHint.text = $"{PlantName(item.PlantCard.plant)} ({InventorySellPrice(item.PlantCard)}阳光)";
    }
    private bool Inside(RectTransform rect, Vector2 position)
    {
        if (rect == null || !rect.gameObject.activeInHierarchy) return false;
        return RectTransformUtility.RectangleContainsScreenPoint(rect, position, InterfaceCamera);
    }
    private bool InstallPot(HoverGardenToolData tool, int column, int row)
    {
        if (!CanInstallPot(tool, column, row) || Run == null) return false;
        Run.pots ??= new List<HoverGardenPotData>();
        var existing = Run.pots.FirstOrDefault(p => p != null && p.column == column && p.row == row);
        if (existing != null) existing.quality = tool.quality;
        else
        {
            existing = new HoverGardenPotData { column = column, row = row, quality = tool.quality };
            Run.pots.Add(existing);
        }
        existing.installation = Mathf.Max(0f, HoverGardenConfig.Instance.installationSeconds);
        RefreshPotView(existing);
        Run.tools?.Remove(tool);
        RefreshEquipmentBadges();
        RefreshQualityIndicators();
        return true;
    }
    private bool InstallPot(HoverGardenDragItem source, int column, int row)
    {
        if (source?.Tool == null) return false;
        return InstallPot(source.Tool, column, row);
    }
    private bool InstallReader(HoverGardenDragItem source, HoverGardenCard target)
    {
        if (source?.Tool == null || source.Tool.tool != HoverGardenTool.Reader || target?.Data == null) return false;
        if (target.Data.reader >= source.Tool.quality || Run?.tools?.Remove(source.Tool) != true) return false;
        target.Data.reader = source.Tool.quality;
        target.Data.installation = Mathf.Max(0f, HoverGardenConfig.Instance.installationSeconds);
        RefreshEquipmentBadges();
        RefreshDock();
        return true;
    }
    public int InventorySellPrice(HoverGardenCardData card)
    {
        if (card == null) return 0;
        var cfg = HoverGardenConfig.Instance;
        int price = Mathf.RoundToInt(PlantDataManager.GetPlantData((int)card.plant).cardPrice);
        return cfg != null ? cfg.Refund(price) : price / 2;
    }
    private bool IsGardenMenuActive(BaseMenu menu)
    {
        return menu != null && menu.gameObject != null && menu.gameObject.activeInHierarchy;
    }
    public bool IsOpenCell(int column, int row)
    {
        var cfg = HoverGardenConfig.Instance;
        int cols = cfg != null && cfg.usableColumns > 0 ? Mathf.Clamp(cfg.usableColumns, 1, 9) : 6;
        int rows = board != null ? Mathf.Max(1, board.roadNum) : 5;
        return column >= 0 && column < cols && row >= 0 && row < rows;
    }
    public bool IsSpecialTool(HoverGardenTool tool)
    {
        return (int)tool >= (int)HoverGardenTool.GrowthShovel;
    }
    public bool IsToolUnlocked(HoverGardenTool tool)
    {
        if (Run == null) return false;
        switch (tool)
        {
            case HoverGardenTool.Pot:
            case HoverGardenTool.Reader:
            case HoverGardenTool.Coffee:
                return true;
            case HoverGardenTool.GrowthShovel: return Run.wave >= 1;
            case HoverGardenTool.SunPulse: return Run.wave >= 2;
            case HoverGardenTool.StasisHourglass: return Run.wave >= 3;
            case HoverGardenTool.HarvestFestival: return Run.wave >= 4;
            case HoverGardenTool.CopyScroll: return Run.wave >= 5;
            case HoverGardenTool.HealingRain: return Run.wave >= 6;
            default: return true;
        }
    }
    public void KeepPanelPaused()
    {
        if (IsGardenMenuActive(panelMenu)) Time.timeScale = 0f;
    }
    private void LateUpdate()
    {
        if (dragItem != null && !dragItem.DragContactIsLive) CancelVisualDrag();
        if (board == null || board != Board.Instance) return;
        interfaceMenu?.RefreshSceneCamera();
        RefreshBadgePositions();
        PositionQualityIndicators();
        UpdateWorkFeedback();
    }
    public void LeaveRun()
    {
        SaveLocalProgress();
        entered = false;
        UIMgr.EnterMainMenu();
    }
    public void MoveVisualDrag(Vector2 screenPosition)
    {
        if (dragItem == null) return;
        if (dragGhost != null) PlaceAtScreen(dragGhost.rectTransform, screenPosition);
        if (CellAtScreen(screenPosition, out int c, out int r))
            PositionAreaDropTarget(c, r);
        else if (interfaceMenu?.AreaDropTarget != null)
            interfaceMenu.AreaDropTarget.gameObject.SetActive(false);
    }
    private void Notice(string text, Nullable<float> time = null)
    {
        if (string.IsNullOrEmpty(text)) return;
        float dur = time ?? (HoverGardenConfig.Instance != null && HoverGardenConfig.Instance.noticeSeconds > 0f ? HoverGardenConfig.Instance.noticeSeconds : 2.5f);
        InGameText.Instance?.EnableText(text, dur);
    }
    private void OnApplicationFocus(bool focused)
    {
        windowFocused = focused;
        if (!focused) SuspendInputAndSave();
    }
    private void OnApplicationPause(bool paused)
    {
        if (paused) SuspendInputAndSave();
    }
    private void SuspendInputAndSave()
    {
        heldPlacementFinger = null;
        ClearFocus();
        CancelVisualDrag();
        SaveLocalProgress();
    }
    private void OnBoardExit()
    {
        ClearResearchDamage();
        CloseVisualInterface();
    }
    private void OnDestroy()
    {
        // Board children may already be tearing down. Retain the last captured state.
        if (!restarting && localSaves != null && Run != null)
            localSaves.SaveHoverGarden(Run);
        if (Instance == this) Instance = null;
    }
    private void OnGardenPotDeath(object value)
    {
        if (!(value is Plant pl) || Run?.pots == null) return;
        var match = potPlants.FirstOrDefault(kv => kv.Value == pl);
        if (match.Key != null)
        {
            potPlants.Remove(match.Key);
            Run.pots.Remove(match.Key);
            DropSun(pl, HoverGardenConfig.Instance != null ? HoverGardenConfig.Instance.Refund(ToolPrice(HoverGardenTool.Pot, match.Key.quality)) : 25);
        }
        RefreshEquipmentBadges();
    }
    public void OnInterfaceMenuExit(HoverGardenInterface menu)
    {
        CancelVisualDrag();
        ClearFocus();
    }
    public void OnPanelMenuExit(HoverGardenPanel menu)
    {
        if (menu != null)
            Time.timeScale = panelPreviousScale > 0f ? panelPreviousScale : 1f;
    }
    private void OnWorldZombieSpawn(object value)
    {
        if (!(value is Zombie z) || Run == null) return;
        if (!enemyLookup.ContainsKey(z)) RegisterEnemy(z, Run.wave);
    }
    public void OpenInventorySale()
    {
        RefreshInventoryPanel();
    }
    public void OpenPlantBlacklist()
    {
        RefreshInventoryPanel();
    }
    private void OpenPlantInspector(HoverGardenPlant plant)
    {
        if (plant == null || !OpenVisualPanel()) return;
        inspectedPlant = plant;
        ShowVisualPanel(panelMenu.PlantInspector);
        RefreshInspector();
    }
    public void OpenResearch()
    {
        RefreshResearch();
    }
    private List<int> OpenRows()
    {
        int rows = board != null ? Mathf.Max(1, board.roadNum) : 5;
        var res = new List<int>(rows);
        for (int r = 0; r < rows; r++) res.Add(r);
        return res;
    }
    public void OpenStageTools()
    {
        RefreshStageTools();
    }
    private void OpenVisualHelp()
    {
        if (!OpenVisualPanel()) return;
        ShowVisualPanel(panelMenu.Help);
    }
    private bool OpenVisualPanel()
    {
        if (panelMenu == null)
        {
            var pf = Resources.Load<GameObject>("ui/prefabs/HoverGardenPanel");
            if (pf != null)
            {
                var parent = GameAPP.canvasUp != null ? GameAPP.canvasUp.transform : null;
                var go = parent != null ? Instantiate(pf, parent, false) : Instantiate(pf);
                panelMenu = go.GetComponent<HoverGardenPanel>();
            }
        }
        if (panelMenu == null) return false;
        panelPreviousScale = Time.timeScale;
        Time.timeScale = 0f;
        panelMenu.gameObject.SetActive(true);
        panelMenu.Bind(this);
        BindPanelEvents();
        CancelVisualDrag();
        CancelHeldPlacement(false);
        return true;
    }
    public void OpenWorkshop()
    {
        CloseVisualPanel();
    }
    private void PlaceAtScreen(RectTransform rect, Vector2 screen)
    {
        if (rect == null) return;
        var parentRect = rect.parent as RectTransform;
        if (parentRect == null) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screen, InterfaceCamera, out var local))
            rect.anchoredPosition = local;
    }
    private HoverGardenPlant PlantAtScreen(Vector2 screen)
    {
        var cam = Camera.main;
        if (cam == null) return null;
        Vector2 world = cam.ScreenToWorldPoint(screen);
        return plants.FirstOrDefault(p => p != null && p.Plant != null && Vector2.Distance(p.Plant.transform.position, world) < 0.7f);
    }
    private static int PlantClass(PlantType type)
    {
        if (Lawnf.IsUltiPlant((int)type)) return 3;
        if (Lawnf.IsSuperPlant((int)type)) return 2;
        if (Lawnf.IsBasicPlant((int)type)) return 0;
        return 1;
    }
    private bool PlantFromDock(HoverGardenCardData data, int column, int row)
    {
        if (data == null || Run == null || CreatePlant.Instance == null || !IsOpenCell(column, row)) return false;
        var go = CreatePlant.Instance.SetPlant(column, row, (int)data.plant, null, default, true);
        if (go == null || !go.TryGetComponent<Plant>(out var pl)) return false;
        var hp = HoverGardenPlant.Apply(pl, new HoverGardenPlantData { kind = data.kind, quality = Mathf.Clamp(data.quality, 1, 5), purchaseCost = ToolPrice(HoverGardenTool.Pot, data.quality) });
        Run.inventory?.Remove(data);
        RefreshPlantFeedback(hp);
        RefreshDock();
        return true;
    }
    private Sprite PlantIcon(PlantType type)
    {
        var pv = GameAPP.prePlantPrefab[(int)type] ?? GameAPP.plantPrefab[(int)type];
        var sr = pv != null ? pv.GetComponentInChildren<SpriteRenderer>(true) : null;
        return sr != null ? sr.sprite : null;
    }
    private string PlantName(PlantType type)
    {
        return Lawnf.GetName(type);
    }
    private void PositionAreaDropTarget(int column, int row)
    {
        if (interfaceMenu?.AreaDropTarget == null || Camera.main == null) return;
        Vector3 world = new Vector3(Lawnf.GetBoxXFromColumn(column), Lawnf.GetBoxYFromRow(row), 0f);
        Vector2 screen = Camera.main.WorldToScreenPoint(world);
        interfaceMenu.AreaDropTarget.gameObject.SetActive(true);
        PlaceAtScreen(interfaceMenu.AreaDropTarget.rectTransform, screen);
    }
    private void PositionQualityIndicators()
    {
        var cam = Camera.main;
        if (cam == null) return;
        foreach (var kv in qualityIndicators)
        {
            if (kv.Key == null || kv.Key.Plant == null || kv.Value == null || kv.Value.Rect == null) continue;
            PlaceAtScreen(kv.Value.Rect, cam.WorldToScreenPoint(kv.Key.Plant.transform.position));
        }
    }
    public string SpecialToolDescription(HoverGardenTool tool, int quality)
    {
        var cfg = HoverGardenConfig.Instance;
        string qName = cfg != null ? cfg.QualityName(quality) : $"品质{quality}";
        switch (tool)
        {
            case HoverGardenTool.Pot: return $"{qName}花盆：放置于格子提升植物工作速度 {PotSpeedPreview(quality) * 100f:0}%";
            case HoverGardenTool.Reader: return $"{qName}读卡器：安装于卡槽加速冷却 ({ReaderSpeed(quality):0.##}x)";
            case HoverGardenTool.Coffee: return $"{qName}咖啡：为植物提神 +{(CoffeeSpeed(quality) - 1f) * 100f:0}% 速度 ({CoffeeDuration:0.#}秒)";
            case HoverGardenTool.GrowthShovel: return "培育铲：回收植物并返还高额阳光，保留花盆";
            case HoverGardenTool.SunPulse: return "阳光脉冲：立刻推动3x3范围产光/育种进度";
            case HoverGardenTool.StasisHourglass: return "时停沙漏：短时间冻结附近僵尸移动";
            case HoverGardenTool.HarvestFestival: return "丰收庆典：立刻收获所有植物当前产光/育种";
            case HoverGardenTool.CopyScroll: return "复制卷轴：复制选定植物卡片到库存";
            case HoverGardenTool.HealingRain: return "治愈之雨：治疗3x3范围植物生命";
            default: return qName;
        }
    }
    private float PotSpeedPreview(int quality)
    {
        var cfg = HoverGardenConfig.Instance;
        int idx = Mathf.Clamp(quality - 1, 0, 4);
        float speed = cfg != null && cfg.potSpeeds != null && idx < cfg.potSpeeds.Length ? cfg.potSpeeds[idx] : 0f;
        return speed * (1f + ResearchLevel(HoverGardenResearch.Pot) * (cfg != null ? cfg.researchPotStep : 0f));
    }
    public float PotSpeed(int column, int row)
    {
        if (Run?.pots == null) return 0f;
        var pot = Run.pots.FirstOrDefault(p => p != null && p.column == column && p.row == row);
        if (pot == null || pot.installation > 0f) return 0f;
        return PotSpeedPreview(pot.quality);
    }
    public static void PrepareRun(SurvivalData saved)
    {
        preparedRun = CopyRun(saved?.hoverGardenRun);
    }

    public static void PrepareRun(HoverGardenRunData saved)
    {
        preparedRun = CopyRun(saved);
    }

    private static HoverGardenRunData CopyRun(HoverGardenRunData run) =>
        run == null ? null : JsonUtility.FromJson<HoverGardenRunData>(JsonUtility.ToJson(run));
    public HoverGardenCardData ProducePlant(int quality, int recipe, int productionIndex = 0)
    {
        var config = HoverGardenConfig.Instance;
        BuildProductionPools();
        var previousRandomState = UnityEngine.Random.state;
        try
        {
            if (Run != null)
            {
                Run.productionRolls++;
                UnityEngine.Random.InitState(unchecked((Run.productionRolls * 25919) ^ Run.randomSeed));
            }

            int plantClass = config.RollPlantClass(quality);
            if (quality == 5 && Run?.nurseryQuality >= 5 && productionIndex > 0
                && config.nurseryOrderInterval > 0 && productionIndex % config.nurseryOrderInterval == 0)
                plantClass = 3;

            var pool = productionPools[Mathf.Clamp(recipe, 0, 2), plantClass];
            if (pool.Count == 0) pool = productionPools[2, 0];
            var allowed = Run?.plantBlacklist != null && Run.plantBlacklist.Count > 0
                ? pool.Where(type => !Run.plantBlacklist.Contains(type)).ToList() : pool;
            if (allowed.Count == 0) allowed = pool;

            int productQuality = Mathf.Clamp(quality, 1, 5);
            float upgradeChance = Run?.nurseryQuality >= 2 ? config.selectiveBreedingChance : config.higherQualityChance;
            if (productQuality < 5 && UnityEngine.Random.value < upgradeChance)
                productQuality++;
            return new HoverGardenCardData
            {
                id = Guid.NewGuid().ToString("N"),
                kind = HoverGardenKind.Combat,
                plant = allowed.Count > 0 ? allowed[UnityEngine.Random.Range(0, allowed.Count)] : PlantType.Peashooter,
                quality = productQuality
            };
        }
        finally
        {
            UnityEngine.Random.state = previousRandomState;
        }
    }
    public int ProductionSunAmount(HoverGardenPlant plant)
    {
        var cfg = HoverGardenConfig.Instance;
        int qIdx = plant != null && plant.Data != null ? Mathf.Clamp(plant.Data.quality - 1, 0, 4) : 0;
        int baseAmt = cfg != null && cfg.sunAmounts != null && qIdx < cfg.sunAmounts.Length && cfg.sunAmounts[qIdx] > 0 ? cfg.sunAmounts[qIdx] : (25 * (qIdx + 1));
        float multiplier = 1f + ResearchLevel(HoverGardenResearch.SunGain) * (cfg != null ? cfg.researchSunStep : 0f);
        return Mathf.Max(1, Mathf.RoundToInt(baseAmt * multiplier));
    }
    public float ReaderSpeed(int quality)
    {
        var cfg = HoverGardenConfig.Instance;
        int idx = Mathf.Clamp(quality - 1, 0, 4);
        float baseSpd = cfg != null && cfg.readerSpeeds != null && idx < cfg.readerSpeeds.Length ? cfg.readerSpeeds[idx] : 1f;
        float step = cfg != null ? cfg.researchReaderStep : 0f;
        return Mathf.Max(0f, baseSpd * (1f + ResearchLevel(HoverGardenResearch.Reader) * step));
    }
    private bool RecycleVisualItem(HoverGardenDragItem source)
    {
        if (source == null || Run == null) return false;
        int refund = 0;
        if (source.PlantCard != null && Run.inventory != null && Run.inventory.Remove(source.PlantCard))
            refund = InventorySellPrice(source.PlantCard);
        else if (source.Tool != null && Run.tools != null && Run.tools.Remove(source.Tool))
            refund = HoverGardenConfig.Instance != null ? HoverGardenConfig.Instance.Refund(ToolPrice(source.Tool.tool, source.Tool.quality)) : 25;
        else if (ReturnVisualItem(source) && Run.tools != null && Run.tools.Count > 0)
        {
            var last = Run.tools[Run.tools.Count - 1];
            Run.tools.RemoveAt(Run.tools.Count - 1);
            refund = HoverGardenConfig.Instance != null ? HoverGardenConfig.Instance.Refund(ToolPrice(last.tool, last.quality)) : 25;
        }
        if (refund <= 0) return false;
        DropRecycledSun(refund);
        RefreshDock();
        return true;
    }
    private void RefreshBadgePositions()
    {
        var cam = Camera.main;
        if (cam == null) return;
        foreach (var kv in readerBadges)
        {
            if (kv.Key == null || kv.Value == null) continue;
            PlaceAtScreen(kv.Value.transform as RectTransform, cam.WorldToScreenPoint(kv.Key.transform.position));
        }
        foreach (var kv in potBadges)
        {
            if (kv.Key == null || kv.Value == null) continue;
            PlaceAtScreen(kv.Value.transform as RectTransform, cam.WorldToScreenPoint(new Vector3(Lawnf.GetBoxXFromColumn(kv.Key.column), Lawnf.GetBoxYFromRow(kv.Key.row), 0f)));
        }
    }
    private void RefreshDock()
    {
        if (interfaceMenu?.DockItems == null) return;
        var items = interfaceMenu.DockItems;
        int cap = items.Length;
        if (dockPlants)
        {
            var inv = SortedInventory();
            int start = Mathf.Clamp(dockPage, 0, Mathf.Max(0, (inv.Count - 1) / Mathf.Max(1, cap))) * cap;
            for (int i = 0; i < cap; i++)
            {
                var view = items[i];
                if (view == null) continue;
                int idx = start + i;
                var card = idx < inv.Count ? inv[idx] : null;
                view.PlantCard = card;
                view.Tool = null;
                view.gameObject.SetActive(card != null);
                if (card != null) BindDragItem(view, card.quality, PlantIcon(card.plant), PlantName(card.plant));
            }
            if (interfaceMenu.EmptyPlants != null) interfaceMenu.EmptyPlants.gameObject.SetActive(inv.Count == 0);
        }
        else
        {
            var tools = Run?.tools ?? new List<HoverGardenToolData>();
            int start = Mathf.Clamp(dockPage, 0, Mathf.Max(0, (tools.Count - 1) / Mathf.Max(1, cap))) * cap;
            for (int i = 0; i < cap; i++)
            {
                var view = items[i];
                if (view == null) continue;
                int idx = start + i;
                var tool = idx < tools.Count ? tools[idx] : null;
                view.Tool = tool;
                view.PlantCard = null;
                view.gameObject.SetActive(tool != null);
                if (tool != null) BindDragItem(view, tool.quality, ToolIcon(tool.tool), ToolName(tool.tool));
            }
            if (interfaceMenu.EmptyItems != null) interfaceMenu.EmptyItems.gameObject.SetActive(tools.Count == 0);
        }
        RefreshSelectedTool();
        RefreshHeldItemColor();
    }
    private void RefreshEquipmentBadges()
    {
        RefreshBadgePositions();
        RefreshQualityIndicators();
    }
    private void RefreshHeldItemColor()
    {
        if (interfaceMenu?.DockItems != null)
        {
            foreach (var v in interfaceMenu.DockItems)
            {
                if (v == null || v.Frame == null) continue;
                bool sel = (heldInventoryPlant != null && v.PlantCard == heldInventoryPlant) || (heldInventoryPot != null && v.Tool == heldInventoryPot);
                v.Frame.color = sel ? Color.yellow : Color.white;
            }
        }
    }
    private void RefreshInspector()
    {
        if (panelMenu == null || inspectedPlant?.Plant == null || inspectedPlant.Data == null) return;
        var cfg = HoverGardenConfig.Instance;
        string qName = cfg != null ? cfg.QualityName(inspectedPlant.Data.quality) : $"Q{inspectedPlant.Data.quality}";
        if (panelMenu.InspectorTitle != null) panelMenu.InspectorTitle.text = $"{qName} / {PlantName((PlantType)inspectedPlant.Plant.thePlantType)}";
        if (panelMenu.PlantStats != null) panelMenu.PlantStats.text = $"生命 {inspectedPlant.Plant.thePlantHealth}/{inspectedPlant.Plant.thePlantMaxHealth}\n工作倍率 {inspectedPlant.WorkRate:0.##}x";
        if (panelMenu.PlantPortrait != null) panelMenu.PlantPortrait.sprite = PlantIcon((PlantType)inspectedPlant.Plant.thePlantType);
    }
    private void RefreshInventoryPanel()
    {
        if (panelMenu == null) return;
        panelMenu.RefreshView();
        if (panelMenu.BlacklistAddButtons != null && panelMenu.BlacklistAddLabels != null)
        {
            var cands = BlacklistCandidates();
            for (int i = 0; i < panelMenu.BlacklistAddButtons.Length; i++)
            {
                int pos = blacklistAddPage * panelMenu.BlacklistAddButtons.Length + i;
                bool valid = pos < cands.Count;
                if (panelMenu.BlacklistAddButtons[i] != null) panelMenu.BlacklistAddButtons[i].gameObject.SetActive(valid);
                if (valid && i < panelMenu.BlacklistAddLabels.Length && panelMenu.BlacklistAddLabels[i] != null)
                    panelMenu.BlacklistAddLabels[i].text = PlantName(cands[pos]);
            }
        }
        if (panelMenu.BlacklistRemoveButtons != null && panelMenu.BlacklistRemoveLabels != null)
        {
            var bl = Run?.plantBlacklist ?? new List<PlantType>();
            for (int i = 0; i < panelMenu.BlacklistRemoveButtons.Length; i++)
            {
                int pos = blacklistRemovePage * panelMenu.BlacklistRemoveButtons.Length + i;
                bool valid = pos < bl.Count;
                if (panelMenu.BlacklistRemoveButtons[i] != null) panelMenu.BlacklistRemoveButtons[i].gameObject.SetActive(valid);
                if (valid && i < panelMenu.BlacklistRemoveLabels.Length && panelMenu.BlacklistRemoveLabels[i] != null)
                    panelMenu.BlacklistRemoveLabels[i].text = PlantName(bl[pos]);
            }
        }
    }
    private void RefreshPanelState()
    {
        panelMenu?.RefreshView();
        RefreshInventoryPanel();
        RefreshStageTools();
        RefreshResearch();
        RefreshInspector();
    }
    public void RefreshPlantFeedback(HoverGardenPlant plant)
    {
        if (plant == null) return;
        if (workFeedback.TryGetValue(plant, out var view) && view != null)
        {
            UpdateFeedbackLabel(plant, view);
            UpdateFeedbackPosition(plant, view);
        }
    }
    private void RefreshPlantIndicators()
    {
        foreach (var p in plants)
        {
            if (p == null) continue;
            RefreshPlantFeedback(p);
        }
    }
    private bool RefreshPotView(HoverGardenPotData pot)
    {
        if (pot == null || !IsOpenCell(pot.column, pot.row)) return false;
        if (potPlants.TryGetValue(pot, out var cur) && cur != null) return true;
        if (CreatePlant.Instance == null) return false;
        var go = CreatePlant.Instance.SetPlant(pot.column, pot.row, (int)PlantType.Pot, null, default, true);
        if (go != null && go.TryGetComponent<Plant>(out var pl))
        {
            potPlants[pot] = pl;
            return true;
        }
        return false;
    }
    private void RefreshQualityIndicators()
    {
        PositionQualityIndicators();
    }
    private void RefreshResearch()
    {
        panelMenu?.RefreshView();
    }
    private void RefreshSelectedTool()
    {
        if (upgradeToolLabel == null && upgradeToolButton == null) return;
        if (selectedTool == null)
        {
            SetGardenButtonState(upgradeToolButton, false);
            return;
        }
        bool canUpgrade = selectedTool.quality < 5 && (Run != null && (Run.totalSun - Run.spentSun) >= ToolPrice(selectedTool.tool, selectedTool.quality + 1));
        if (upgradeToolLabel != null)
            upgradeToolLabel.text = selectedTool.quality < 5 ? $"升级 ({ToolPrice(selectedTool.tool, selectedTool.quality + 1)})" : "已满级";
        SetGardenButtonState(upgradeToolButton, canUpgrade);
    }
    private void RefreshSidebarShop()
    {
        if (interfaceMenu == null) return;
        interfaceMenu.RefreshBalances();
        interfaceMenu.RefreshShopProducts();
        var all = (interfaceMenu.Products ?? Array.Empty<HoverGardenPanel.Product>())
            .Concat(interfaceMenu.SpecialProducts ?? Array.Empty<HoverGardenPanel.Product>());
        foreach (var p in all)
        {
            if (p == null) continue;
            int q = Mathf.Max(1, p.Quality);
            if (p.Price != null) p.Price.text = ToolPrice(p.Tool, q).ToString();
            if (p.Description != null)
            {
                string description = SpecialToolDescription(p.Tool, q);
                int separator = description.IndexOf('：');
                p.Description.text = separator < 0 ? description : description.Substring(separator + 1);
            }
            if (p.UnlockHint != null) p.UnlockHint.text = ToolUnlockText(p.Tool);
            SetGardenButtonState(p.Button, IsToolUnlocked(p.Tool) && (Run != null && (Run.totalSun - Run.spentSun) >= ToolPrice(p.Tool, q)));
        }
    }
    private void RefreshStageTools()
    {
        panelMenu?.RefreshView();
    }
    private void RefreshWorkFeedback()
    {
        foreach (var p in plants)
            if (p != null) RefreshPlantFeedback(p);
    }
    private HoverGardenEnemy RegisterEnemy(Zombie zombie, int wave)
    {
        if (zombie == null) return null;
        if (enemyLookup.TryGetValue(zombie, out var ex) && ex != null) return ex;
        if (!zombie.gameObject.TryGetComponent<HoverGardenEnemy>(out var comp))
            comp = zombie.gameObject.AddComponent<HoverGardenEnemy>();
        comp.Zombie = zombie;
        comp.Wave = wave;
        comp.Anchor = zombie.transform.position;
        enemies.Add(comp);
        enemyLookup[zombie] = comp;
        return comp;
    }
    public void RegisterPlant(HoverGardenPlant plant)
    {
        if (plant != null && !plants.Contains(plant)) plants.Add(plant);
    }
    public void ReinforceZombie(Zombie zombie)
    {
        var cfg = HoverGardenConfig.Instance;
        if (zombie == null || cfg == null || Run == null) return;
        int wave = activeSpawn?.wave ?? Run.wave;
        float growth = cfg.HealthGrowth(wave);
        bool isGiant = cfg.giantTypes != null && cfg.giantTypes.Contains((ZombieType)zombie.theZombieType);
        float hpMult = Mathf.Max(0.1f, cfg.zombieHealth > 0f ? cfg.zombieHealth : 1f) * growth;
        float hpCap = isGiant ? cfg.giantHealthCap : cfg.normalHealthCap;
        var tuning = cfg.zombieOverrides?.FirstOrDefault(t => t != null && t.zombie == (ZombieType)zombie.theZombieType);
        if (tuning != null)
        {
            hpMult *= Mathf.Max(0.01f, tuning.healthMultiplier);
            if (tuning.healthCap > 0f) hpCap = tuning.healthCap;
        }
        Lawnf.SetZombieHealth(zombie, hpMult);
        if (hpCap > 0f && zombie.theHealth > hpCap) zombie.theHealth = Mathf.RoundToInt(hpCap);
        if (cfg.zombieSpeedMultiplier > 0f) zombie.theSpeed *= cfg.zombieSpeedMultiplier;
        if (wave < cfg.healthGrowthStartWave && cfg.zombieAttackMultiplier > 0f)
            zombie.theAttackDamage = Mathf.Max(1, Mathf.RoundToInt(zombie.theAttackDamage * cfg.zombieAttackMultiplier));
    }
    private void RemovePotView(HoverGardenPotData pot)
    {
        if (pot == null) return;
        if (potPlants.TryGetValue(pot, out var pl) && pl != null)
            Destroy(pl.gameObject);
        potPlants.Remove(pot);
    }
    public int ResearchCost(HoverGardenResearch research)
    {
        int lvl = ResearchLevel(research);
        var cfg = HoverGardenConfig.Instance;
        if (!Enum.IsDefined(typeof(HoverGardenResearch), research) || cfg?.researchCosts == null
            || lvl >= cfg.researchCosts.Length) return 0;
        return Mathf.Max(0, cfg.researchCosts[lvl]);
    }
    public string ResearchDescription(HoverGardenResearch research)
    {
        var cfg = HoverGardenConfig.Instance;
        int lvl = ResearchLevel(research);
        switch (research)
        {
            case HoverGardenResearch.SunGain:
                return $"每级使产光植物单次产量+{((cfg != null ? cfg.researchSunStep * 100f : 15f)):0}% (当前Lv.{lvl})";
            case HoverGardenResearch.Reader:
                return $"每级提升读卡器读取速度+{((cfg != null ? cfg.researchReaderStep * 100f : 15f)):0}% (当前Lv.{lvl})";
            case HoverGardenResearch.Pot:
                return $"每级提升花盆加速+{((cfg != null ? cfg.researchPotStep * 100f : 15f)):0}% (当前Lv.{lvl})";
            case HoverGardenResearch.CoffeeDuration:
                return $"每级延长咖啡持续时间+{((cfg != null ? cfg.researchCoffeeSeconds : 3f)):0.#}秒 (当前Lv.{lvl} / {CoffeeDuration:0.#}秒)";
            case HoverGardenResearch.CoffeeEfficiency:
                return $"每级额外增加咖啡加速+{((cfg != null ? cfg.researchCoffeeStep * 100f : 20f)):0}% (当前Lv.{lvl})";
            case HoverGardenResearch.Damage:
                return $"每级提升全局植物伤害+{((cfg != null ? cfg.researchDamageStep * 100f : 15f)):0}% (当前Lv.{lvl})";
            case HoverGardenResearch.Hover:
                return $"每级提升悬浮研究协同收益+{((cfg != null ? cfg.researchHoverStep * 100f : 10f)):0}% (当前Lv.{lvl})";
            default:
                return string.Empty;
        }
    }
    public int ResearchLevel(HoverGardenResearch research)
    {
        if (Run?.researchLevels == null) return 0;
        int idx = (int)research;
        return idx >= 0 && idx < Run.researchLevels.Length ? Mathf.Max(0, Run.researchLevels[idx]) : 0;
    }
    public string ResearchName(HoverGardenResearch research)
    {
        switch (research)
        {
            case HoverGardenResearch.SunGain: return "阳光增幅";
            case HoverGardenResearch.Reader: return "读卡超频";
            case HoverGardenResearch.Pot: return "花盆共振";
            case HoverGardenResearch.CoffeeDuration: return "浓醇续航";
            case HoverGardenResearch.CoffeeEfficiency: return "提神催化";
            case HoverGardenResearch.Damage: return "火力强化";
            case HoverGardenResearch.Hover: return "悬浮增效";
            default: return research.ToString();
        }
    }
    public void RestartRun()
    {
        var freshRun = new HoverGardenRunData();
        InitializeNewRun(freshRun);
        RestartWith(freshRun);
    }
    private void RestoreSunDrops()
    {
        if (Run?.sunDrops == null) return;
        foreach (var d in Run.sunDrops.ToList())
            if (d != null && !sunViews.ContainsKey(d.id))
                CreateSunView(d);
    }
    private void ResumeRun()
    {
        BuildCards();
        RestoreSunDrops();
    }
    public void RetryCheckpoint()
    {
        var saved = SaveInfo.Instance != null ? SaveInfo.Instance.GetSurvivalData(41, 0) : null;
        var checkpoint = CopyRun(saved?.hoverGardenRun);
        if (checkpoint == null)
        {
            GameAPP.PlaySoundNotPause(26);
            InGameText.Instance?.ShowText("没有可重试的波次存档", 2.5f, -400f);
            return;
        }
        RestartWith(checkpoint);
    }

    private void RestartWith(HoverGardenRunData requestedRun)
    {
        if (restarting || board == null || Board.Instance != board) return;
        restarting = true;
        // UIMgr loads the normal resume save. The newly created board claims this explicit restart in Awake.
        restartRun = requestedRun;
        try
        {
            UIMgr.EnterGame((int)LevelType.Survival, (int)SurvivalLevel.HoverGarden);
        }
        finally
        {
            restartRun = null;
            var newBoard = Board.Instance;
            if (newBoard == null || newBoard == board || !newBoard.TryGetComponent<HoverGardenManager>(out var garden)
                || (garden.pendingRestartRun != requestedRun && garden.Run != requestedRun))
            {
                // If scene creation failed, allow the old board to keep its saved run.
                preparedRun = null;
                restarting = false;
            }
        }
    }
    private bool ReturnVisualItem(HoverGardenDragItem source)
    {
        if (source == null || Run == null) return false;
        if (source.Pot != null)
        {
            RemovePotView(source.Pot);
            Run.pots?.Remove(source.Pot);
            Run.tools ??= new List<HoverGardenToolData>();
            Run.tools.Add(new HoverGardenToolData { id = Guid.NewGuid().ToString("N"), tool = HoverGardenTool.Pot, quality = source.Pot.quality });
            RefreshEquipmentBadges();
            RefreshDock();
            return true;
        }
        return false;
    }
    private void SaveWaveCheckpoint()
    {
        if (Run == null || SaveInfo.Instance == null || board == null) return;
        CaptureRun();
        var data = new SurvivalData
        {
            name = $"超级叠叠乐 / {CheckpointLabel}",
            version = Application.version,
            savedTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            hoverGardenRun = CopyRun(Run),
            plants = new List<SavePlantData>(Run.plants)
        };
        SaveInfo.Instance.SaveSurvivalData(data, 41, 0);
        Notice($"超级叠叠乐 / {CheckpointLabel}\n\n波次中途的操作不保存，重进从此处继续");
    }
    private void SelectHeldPlacement(HoverGardenDragItem view)
    {
        if (view == null) return;
        heldInventoryPlant = view.PlantCard;
        heldInventoryPot = view.Tool != null && view.Tool.tool == HoverGardenTool.Pot ? view.Tool : null;
        RefreshHeldItemColor();
        ClearVisualHint();
        GameAPP.PlaySound(27);
    }
    public void SelectVisualItem(HoverGardenDragItem item)
    {
        if (item == null) return;
        selectedTool = item.Tool;
        SelectHeldPlacement(item);
        HintVisualItem(item);
        RefreshSelectedTool();
    }
    public int SellInventoryQuality(int quality)
    {
        if (Run?.inventory == null) return 0;
        var targets = Run.inventory.Where(c => c != null && c.quality == quality).ToList();
        if (targets.Count == 0) return 0;
        int total = 0;
        foreach (var c in targets)
        {
            total += InventorySellPrice(c);
            Run.inventory.Remove(c);
            if (ReferenceEquals(heldInventoryPlant, c)) heldInventoryPlant = null;
        }
        if (total > 0) DropRecycledSun(total);
        RefreshDock();
        RefreshInventoryPanel();
        return targets.Count;
    }
    private void SellInventorySelection()
    {
        if (Run?.inventory == null || heldInventoryPlant == null) return;
        var sel = heldInventoryPlant;
        if (!Run.inventory.Remove(sel)) return;
        int refund = InventorySellPrice(sel);
        CancelHeldPlacement(true);
        DropRecycledSun(refund);
        RefreshDock();
        ClearVisualHint();
        RefreshInventoryPanel();
    }
    private void SetDockTab(bool plantsTab)
    {
        BindVisualInterface();
        CloseVisualPanel();
    }
    private void SetGardenButtonState(TheButton button, bool enabled)
    {
        if (button == null) return;
        button.Interactable = enabled;
        if (button.TryGetComponent<CanvasGroup>(out var cg)) cg.alpha = enabled ? 1f : 0.45f;
    }
    public void SetPlantBlacklisted(PlantType type, bool blocked)
    {
        if (Run == null) return;
        Run.plantBlacklist ??= new List<PlantType>();
        if (blocked)
        {
            if (!Run.plantBlacklist.Contains(type)) Run.plantBlacklist.Add(type);
        }
        else
        {
            Run.plantBlacklist.Remove(type);
        }
        RefreshInventoryPanel();
    }
    public void ShowHelp()
    {
        OpenVisualHelp();
    }
    public void ShowInventory(bool discard = false)
    {
        BindVisualInterface();
        CloseVisualPanel();
    }
    public void ShowShop()
    {
        CloseVisualPanel();
    }
    private void ShowSidebarShop(int tab)
    {
        shopTab = Mathf.Max(0, tab);
        if (interfaceMenu?.ShopSidebar != null)
            interfaceMenu.ShopSidebar.gameObject.SetActive(true);
        if (interfaceMenu?.ShopPages != null)
        {
            for (int i = 0; i < interfaceMenu.ShopPages.Length; i++)
                if (interfaceMenu.ShopPages[i] != null)
                    interfaceMenu.ShopPages[i].gameObject.SetActive(i == shopTab);
        }
        RefreshSidebarShop();
        CursorChange.SetDefaultCursor();
    }
    private void ShowVisualPanel(RectTransform panel)
    {
        panelMenu?.ShowPanel(panel);
    }
    public List<HoverGardenCardData> SortedInventory()
    {
        if (Run?.inventory == null) return new List<HoverGardenCardData>();
        return Run.inventory
            .Where(c => c != null)
            .OrderByDescending(c => c.quality)
            .ThenBy(c => PlantName(c.plant))
            .ToList();
    }
    private HoverGardenEnemy SpawnEnemy(HoverGardenSpawnData data)
    {
        if (board?.createZombie == null) return null;
        int type = (int)data.type;
        if (GameAPP.zombiePrefab[type] == null) type = (int)ZombieType.NormalZombie;
        if (GameAPP.zombiePrefab[type] == null) return null;

        activeSpawn = data;
        try
        {
            var go = board.createZombie.SetZombie(9, data.row, type, 0f, false);
            return go != null && go.TryGetComponent<Zombie>(out var zombie)
                ? RegisterEnemy(zombie, data.wave) : null;
        }
        finally
        {
            activeSpawn = null;
        }
    }

    public bool SpendSun(int amount)
    {
        if (Run == null || amount < 0) return false;
        float avail = Run.totalSun - Run.spentSun;
        if (avail + 0.01f < amount) return false;
        Run.spentSun += amount;
        if (board != null) board.theSun = Mathf.RoundToInt(Mathf.Max(0f, Run.totalSun - Run.spentSun));
        return true;
    }
    public string StageReward(HoverGardenKind kind, int quality)
    {
        var cfg = HoverGardenConfig.Instance;
        if (cfg == null) return string.Empty;
        return kind == HoverGardenKind.Nursery ? cfg.ProductionDescription(quality) : $"{cfg.QualityName(quality)} / {ProductionSunAmount(null)}阳光";
    }
    public int StageToolQuality(HoverGardenTool tool)
    {
        if (Run == null) return 1;
        return Mathf.Clamp(Run.wave / 3 + 1, 1, 5);
    }
    private void StartRun()
    {
        if (Run != null && Run.emergencies <= 0 && HoverGardenConfig.Instance != null)
            Run.emergencies = Mathf.Max(1, HoverGardenConfig.Instance.emergencyUses);
        ResumeRun();
        SaveWaveCheckpoint();
    }
    private void StartWave(int wave)
    {
        Run.wave = wave;
        board.theWave = wave;
        var cfg = Config;
        var rows = OpenRows();
        if (rows.Count == 0) return;
        int count = cfg.WaveEnemyCount(wave);
        int budget = cfg.WaveBudget(wave);
        var selected = new Dictionary<ZombieType, int>();
        var rules = cfg.zombieRules ?? new List<HoverGardenZombieRule>();
        var randomState = UnityEngine.Random.state;
        try
        {
            UnityEngine.Random.InitState(unchecked((wave * 7919) ^ Run.randomSeed));
            for (int i = 0; i < count; i++)
            {
                ZombieType type = cfg.defaultZombie;
                int cost = Mathf.Max(1, cfg.defaultZombieBudgetCost);
                float roll = UnityEngine.Random.value;
                foreach (var rule in rules)
                {
                    if (rule == null || rule.firstWave < 0 || rule.firstWave > wave ||
                        rule.budgetCost > budget || roll >= rule.rollThreshold ||
                        (rule.maximum > 0 && selected.TryGetValue(rule.zombie, out int used) && used >= rule.maximum))
                        continue;
                    type = rule.zombie;
                    cost = Mathf.Max(1, rule.budgetCost);
                    break;
                }
                selected[type] = selected.TryGetValue(type, out int prior) ? prior + 1 : 1;
                budget -= cost;
                Run.pendingSpawns.Add(new HoverGardenSpawnData
                {
                    type = type, row = rows[i % rows.Count], wave = wave,
                    time = Run.elapsed + cfg.spawnSpread * i / count
                });
            }
        }
        finally
        {
            UnityEngine.Random.state = randomState;
        }
        Run.pendingSpawns.Sort((left, right) => left.time.CompareTo(right.time));
        SaveWaveCheckpoint();
    }

    private static bool IsLivingEnemy(HoverGardenEnemy enemy)
    {
        return enemy != null && enemy.Zombie != null && enemy.Zombie.theHealth > 0;
    }

    private void AdvanceWaveSchedule()
    {
        var cfg = Config;
        if (cfg == null) return;
        if (Run.emergencyDelay <= 0f && Run.wave < int.MaxValue && Run.elapsed >= cfg.WaveTime(Run.wave))
            StartWave(Run.wave + 1);

        var queue = Run.pendingSpawns;
        int living = enemies.Count(IsLivingEnemy);
        int spawnLimit = Mathf.Min(Mathf.Max(1, cfg.spawnsPerFrame), Mathf.Max(1, cfg.aliveLimit) - living);
        for (int spawned = 0; Run.emergencyDelay <= 0f && spawned < spawnLimit && queue.Count > 0; spawned++)
        {
            var next = queue[0];
            if (next.time > Run.elapsed) break;
            queue.RemoveAt(0);
            SpawnEnemy(next);
        }

        bool rewarded = false;
        for (int waveIndex = 0; waveIndex < Run.wave; waveIndex++)
        {
            int wave = waveIndex + 1;
            if (Run.paidWaves.Contains(wave) || queue.Any(spawn => spawn.wave == wave) ||
                enemies.Any(enemy => IsLivingEnemy(enemy) && enemy.Wave == wave))
                continue;
            Run.paidWaves.Add(wave);
            Run.researchPoints++;
            GainSun(cfg.WaveReward(wave));
            rewarded = true;
        }
        if (rewarded) BuildCards();
    }

    private void SyncMovedPots()
    {
        if (Run?.pots == null) return;
        foreach (var kv in potPlants.ToList())
        {
            if (kv.Key == null || kv.Value == null) continue;
            kv.Key.column = kv.Value.thePlantColumn;
            kv.Key.row = kv.Value.thePlantRow;
        }
    }
    private void SyncResearchDamage()
    {
        ClearResearchDamage();
        var cfg = HoverGardenConfig.Instance;
        if (cfg == null) return;
        float dmg = ResearchLevel(HoverGardenResearch.Damage) * Mathf.Max(0f, cfg.researchDamageStep);
        researchDamageContribution = dmg;
        if (dmg > 0f && TravelMgr.Instance != null)
            TravelMgr.Instance.damageAmplification += dmg;
    }
    private void TickToolCooldowns(float delta)
    {
        if (Run?.toolCooldowns == null || delta <= 0f) return;
        for (int i = 0; i < Run.toolCooldowns.Length; i++)
            if (Run.toolCooldowns[i] > 0f)
                Run.toolCooldowns[i] = Mathf.Max(0f, Run.toolCooldowns[i] - delta);
    }
    private Sprite ToolIcon(HoverGardenTool tool)
    {
        if (interfaceMenu?.ToolIcons != null)
        {
            int idx = (int)tool;
            if (idx >= 0 && idx < interfaceMenu.ToolIcons.Length && interfaceMenu.ToolIcons[idx] != null)
                return interfaceMenu.ToolIcons[idx];
        }
        return null;
    }
    internal static string ToolName(HoverGardenTool tool)
    {
        switch (tool)
        {
            case HoverGardenTool.Pot: return "强效花盆";
            case HoverGardenTool.Reader: return "急速读卡器";
            case HoverGardenTool.Coffee: return "浓醇咖啡";
            case HoverGardenTool.GrowthShovel: return "培育铲";
            case HoverGardenTool.SunPulse: return "阳光脉冲";
            case HoverGardenTool.StasisHourglass: return "时停沙漏";
            case HoverGardenTool.HarvestFestival: return "丰收庆典";
            case HoverGardenTool.CopyScroll: return "复制卷轴";
            case HoverGardenTool.HealingRain: return "治愈之雨";
            default: return tool.ToString();
        }
    }
    public int ToolPrice(HoverGardenTool tool, int quality)
    {
        var cfg = HoverGardenConfig.Instance;
        if (cfg == null) return Mathf.Max(25, Mathf.Max(1, quality) * 50);
        int qIdx = Mathf.Clamp(quality - 1, 0, 4);
        switch (tool)
        {
            case HoverGardenTool.Pot: return cfg.potPrices != null && qIdx < cfg.potPrices.Length && cfg.potPrices[qIdx] > 0 ? cfg.potPrices[qIdx] : 50;
            case HoverGardenTool.Reader: return cfg.readerPrices != null && qIdx < cfg.readerPrices.Length && cfg.readerPrices[qIdx] > 0 ? cfg.readerPrices[qIdx] : 50;
            case HoverGardenTool.Coffee: return cfg.coffeePrices != null && qIdx < cfg.coffeePrices.Length && cfg.coffeePrices[qIdx] > 0 ? cfg.coffeePrices[qIdx] : 50;
            default: return cfg.SpecialToolPrice(tool, quality);
        }
    }
    private List<HoverGardenPlant> ToolTargets(HoverGardenToolData item, int column, int row)
    {
        int range = (item != null && (item.tool == HoverGardenTool.SunPulse || item.tool == HoverGardenTool.StasisHourglass || item.tool == HoverGardenTool.HealingRain)) ? 1 : 0;
        return plants.Where(p => p != null && p.Plant != null && Mathf.Abs(p.Plant.thePlantColumn - column) <= range && Mathf.Abs(p.Plant.thePlantRow - row) <= range).ToList();
    }
    public string ToolUnlockText(HoverGardenTool tool)
    {
        if (IsToolUnlocked(tool)) return "已解锁";
        switch (tool)
        {
            case HoverGardenTool.GrowthShovel: return "第1波解锁";
            case HoverGardenTool.SunPulse: return "第2波解锁";
            case HoverGardenTool.StasisHourglass: return "第3波解锁";
            case HoverGardenTool.HarvestFestival: return "第4波解锁";
            case HoverGardenTool.CopyScroll: return "第5波解锁";
            case HoverGardenTool.HealingRain: return "第6波解锁";
            default: return string.Empty;
        }
    }
    public bool TryExplore(HoverGardenKind kind)
    {
        if (Run == null) return false;
        int cur = UnlockedQuality(kind);
        if (cur >= 5) return false;
        int cost = HoverGardenConfig.Instance != null ? HoverGardenConfig.Instance.Price(kind, cur + 1) : (cur + 1) * 100;
        if (!SpendSun(cost)) return false;
        if (kind == HoverGardenKind.Sun) Run.sunQuality = cur + 1;
        else Run.nurseryQuality = cur + 1;
        BuildCards();
        GameAPP.PlaySound(27);
        string qName = HoverGardenConfig.Instance != null ? HoverGardenConfig.Instance.QualityName(cur + 1) : $"品质{cur + 1}";
        Notice($"已升级{(kind == HoverGardenKind.Sun ? "产光" : "育种")}探索至 {qName}");
        return true;
    }
    public bool TryPlaceHeldItem(int column, int row)
    {
        if (!CanPlaceHeldItem(column, row)) return false;
        bool ok = heldInventoryPot != null
            ? InstallPot(heldInventoryPot, column, row)
            : PlantFromDock(heldInventoryPlant, column, row);
        if (ok)
        {
            CancelHeldPlacement(true);
            RefreshDock();
            RefreshEquipmentBadges();
        }
        return ok;
    }
    public bool TryPlant(CardUI card, int column, int row)
    {
        if (card == null || Run == null || board == null || CreatePlant.Instance == null) return false;
        if (!IsOpenCell(column, row)) return false;
        var reader = cards.FirstOrDefault(c => c != null && c.Card == card);
        HoverGardenKind kind = reader?.Data != null ? reader.Data.kind : HoverGardenKind.Combat;
        if (reader?.Data != null && reader.Data.cooldown > 0f) return false;
        int quality = reader?.Data != null ? Mathf.Clamp(reader.Data.quality, 1, 5) : UnlockedQuality(kind);
        int cost = card.theSeedCost > 0 ? card.theSeedCost : (HoverGardenConfig.Instance != null ? HoverGardenConfig.Instance.Price(kind, quality) : 50);
        var gs = GridSystem.GetOrCreate(board);
        var grid = gs?.GetGrid(column, row);
        if (grid != null && grid.plants.Count > 0 &&
            Run.pots?.Any(p => p != null && p.column == column && p.row == row) != true)
            return false;
        if (!SpendSun(cost)) return false;

        var go = CreatePlant.Instance.SetPlant(column, row, card.theSeedType, null, default, true);
        if (go == null || !go.TryGetComponent<Plant>(out var pl))
        {
            Run.spentSun = Mathf.Max(0f, Run.spentSun - cost);
            board.theSun = Mathf.RoundToInt(Mathf.Max(0f, Run.totalSun - Run.spentSun));
            return false;
        }
        FinishCardPlanting(reader, pl, kind, quality, cost);
        return true;
    }

    private void FinishCardPlanting(HoverGardenCard seed, Plant plant, HoverGardenKind kind, int quality, int cost)
    {
        var data = new HoverGardenPlantData { kind = kind, quality = quality, purchaseCost = cost };
        var state = HoverGardenPlant.Apply(plant, data);
        if (seed?.Data != null)
        {
            seed.Data.cooldown = Config?.Cooldown(kind, quality) ?? 0f;
            seed.Tick(0f);
        }
        RefreshPlantFeedback(state);
        RefreshPlantIndicators();
        RefreshQualityIndicators();
    }

    public bool TryStorePlant(HoverGardenCardData data)
    {
        if (data == null || Run == null) return false;
        if (Run.plantBlacklist != null && Run.plantBlacklist.Contains(data.plant)) return false;
        Run.inventory ??= new List<HoverGardenCardData>();
        if (Run.inventory.Count >= InventoryLimit) return false;
        Run.inventory.Add(data);
        RefreshDock();
        return true;
    }
    public int UnlockedQuality(HoverGardenKind kind)
    {
        if (Run == null) return 1;
        return Mathf.Clamp(kind == HoverGardenKind.Sun ? Mathf.Max(1, Run.sunQuality) : Mathf.Max(1, Run.nurseryQuality), 1, 5);
    }
    public void UnregisterEnemy(HoverGardenEnemy enemy)
    {
        if (enemy == null) return;
        enemies.Remove(enemy);
        if (enemy.Zombie != null) enemyLookup.Remove(enemy.Zombie);
    }
    public void UnregisterPlant(HoverGardenPlant plant)
    {
        plants.Remove(plant);
    }
    private void Update()
    {
        UpdateVisualInput();
        SyncMovedPots();
        if (board != null && board == Board.Instance && Time.timeScale > 0f)
            UpdateBattle(Time.deltaTime);
        else
            ClearFocus();
    }
    private void UpdateBattle(float delta)
    {
        if (GameAPP.theGameStatus != 0 || Run?.phase != HoverGardenPhase.Playing || delta <= 0f)
        {
            ClearFocus();
            return;
        }
        UpdatePointerFocus(delta);
        Run.elapsed += delta;
        TickToolCooldowns(delta);
        foreach (var pot in Run.pots)
            if (pot != null && pot.installation > 0f)
                pot.installation = Mathf.Max(0f, pot.installation - delta);
        if (Run.emergencyDelay > 0f) Run.emergencyDelay = Mathf.Max(0f, Run.emergencyDelay - delta);
        foreach (var card in cards) card?.Tick(delta);
        foreach (var plant in plants.ToList()) plant?.Tick(delta);
        AdvanceWaveSchedule();
        UpdateWorkFeedback();
        UpdateHud();
    }
    private void UpdateFeedbackLabel(HoverGardenPlant plant, WorkView view)
    {
        if (plant == null || view?.Label == null) return;
        float pct = plant.WorkProgress * 100f;
        view.Label.text = GameAPP.theGameStatus == 0 ? string.Format("{0} {1:0}%", plant.WorkName, pct) : string.Format("暂停 {0:0}%", pct);
    }
    private void UpdateFeedbackPosition(HoverGardenPlant plant, WorkView view)
    {
        if (plant == null || plant.Plant == null || view?.Rect == null) return;
        view.Rect.gameObject.SetActive(plant.ShowsWorkProgress);
        if (view.Fill != null) view.Fill.fillAmount = plant.WorkProgress;
        if (Camera.main != null)
            PlaceAtScreen(view.Rect, Camera.main.WorldToScreenPoint(plant.Plant.transform.position + Vector3.up * 0.6f));
    }
    private void UpdatePointerFocus(float delta)
    {
        if (!windowFocused || !M16WorldPointer.CanPlay || M16WorldPointer.TouchCount > 1)
        {
            ClearFocus();
            return;
        }
        if (M16WorldPointer.TouchCount == 1)
        {
            var touch = M16WorldPointer.GetTouch(0);
            if (touch.phase == TouchPhase.Canceled || touch.phase == TouchPhase.Ended)
                ClearFocus();
            else
                UpdateFocus(touch.position, delta);
            return;
        }
        if (Application.isMobilePlatform)
        {
            ClearFocus();
            return;
        }
        M16WorldPointer.TryRead(M16WorldPointer.MouseId, out var screen, out _);
        UpdateFocus(screen, delta);
    }

    public void UpdateFocus(Vector2 screenPosition, float delta)
    {
        if (BlocksGardenInput(screenPosition) || dragItem != null || HasHeldPlacement
            || (Mouse.Instance != null && Mouse.Instance.theItemOnMouse != null))
        {
            ClearFocus();
            return;
        }
        var card = CardAtScreen(screenPosition);
        var plant = card == null && !TouchSkillRouter.IsPointerOverUI(M16WorldPointer.MouseId, screenPosition, out _)
            && IOSDisplayAdapter.ContainsGameplayPoint(Camera.main, screenPosition)
            ? PlantAtScreen(screenPosition) : null;
        object nextCandidate = (object)card ?? plant;
        if (!ReferenceEquals(nextCandidate, focusCandidate))
        {
            focusCandidate = nextCandidate;
            focusTime = 0f;
        }
        focusTime += delta;
        bool focused = focusTime >= Mathf.Max(0f, Config?.focusDelay ?? 0f);
        FocusedCard = focused ? card : null;
        FocusedPlant = focused ? plant : null;
    }
    private void UpdateHud()
    {
        interfaceMenu?.RefreshBalances();
        if (Run != null && hud != null)
            hud.text = $"波次 {Run.wave} / 基地生命 {Run.health} / 阳光 {Mathf.Max(0, Run.totalSun - Run.spentSun):0}";
    }
    private void UpdateVisualInput()
    {
        if (!windowFocused) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseVisualPanel();
            CancelVisualDrag();
            CancelHeldPlacement(true);
        }
        if (!HasHeldPlacement || HasOpenPanel || !M16WorldPointer.CanPlay)
        {
            heldPlacementFinger = null;
            return;
        }

        int touchCount = M16WorldPointer.TouchCount;
        if (touchCount > 0)
        {
            if (touchCount != 1)
            {
                heldPlacementFinger = null;
                return;
            }

            var touch = M16WorldPointer.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                heldPlacementFinger = null;
                if (!BlocksGardenInput(touch.position) &&
                    !TouchSkillRouter.IsPointerOverUI(touch.fingerId, touch.position, out _) &&
                    CellAtScreen(touch.position, out _, out _))
                {
                    heldPlacementFinger = touch.fingerId;
                    heldPlacementStart = touch.position;
                }
                return;
            }

            if (heldPlacementFinger != touch.fingerId) return;
            int tapRadius = RetinaPointerInput.TapRadius;
            if (touch.phase == TouchPhase.Canceled ||
                (touch.position - heldPlacementStart).sqrMagnitude > tapRadius * tapRadius)
            {
                heldPlacementFinger = null;
                return;
            }
            if (touch.phase == TouchPhase.Ended)
            {
                heldPlacementFinger = null;
                if (!BlocksGardenInput(touch.position) &&
                    !TouchSkillRouter.IsPointerOverUI(touch.fingerId, touch.position, out _) &&
                    CellAtScreen(touch.position, out int column, out int row))
                    TryPlaceHeldItem(column, row);
            }
            return;
        }

        heldPlacementFinger = null;
        if (M16WorldPointer.TryGetMouseDown(out var screen) && !BlocksGardenInput(screen) &&
            !TouchSkillRouter.IsPointerOverUI(M16WorldPointer.MouseId, screen, out _) &&
            CellAtScreen(screen, out int mouseColumn, out int mouseRow))
            TryPlaceHeldItem(mouseColumn, mouseRow);
    }
    private void UpdateWorkFeedback()
    {
        foreach (var kv in workFeedback.ToList())
        {
            if (kv.Key == null || kv.Value == null) continue;
            UpdateFeedbackPosition(kv.Key, kv.Value);
            UpdateFeedbackLabel(kv.Key, kv.Value);
        }
    }
    private void UpgradeSelectedTool()
    {
        if (selectedTool == null || selectedTool.quality >= 5) return;
        int cost = ToolPrice(selectedTool.tool, selectedTool.quality + 1);
        if (!SpendSun(cost)) return;
        selectedTool.quality++;
        RefreshDock();
        RefreshSelectedTool();
    }
    private bool UseDockCoffee(HoverGardenDragItem source, int column, int row)
    {
        if (source?.Tool == null || source.Tool.tool != HoverGardenTool.Coffee) return false;
        var target = plants.FirstOrDefault(p => p != null && p.Plant != null && p.Plant.thePlantColumn == column && p.Plant.thePlantRow == row);
        if (target?.Data == null) return false;
        target.Data.coffee = CoffeeDuration;
        target.Data.coffeeQuality = source.Tool.quality;
        Run?.tools?.Remove(source.Tool);
        RefreshPlantIndicators();
        RefreshDock();
        return true;
    }
    private void UseEmergency()
    {
        if (!CanUseEmergency()) return;
        var cfg = HoverGardenConfig.Instance;
        Run.emergencies--;
        GainSun(cfg != null ? cfg.EmergencyAmount : 100);
        Run.emergencyDelay = cfg != null ? cfg.emergencySpawnDelay : 3f;
        Notice("已触发应急补给！");
    }
    public bool UseStageTool(HoverGardenToolData item, int column, int row)
    {
        if (!CanUseStageTool(item, column, row)) return false;
        var cfg = HoverGardenConfig.Instance;
        var targets = ToolTargets(item, column, row);
        switch (item.tool)
        {
            case HoverGardenTool.GrowthShovel:
                if (targets.Count > 0)
                {
                    targets[0].RefundShovel();
                    if (targets[0].Plant != null) targets[0].Plant.Die();
                }
                break;
            case HoverGardenTool.SunPulse:
                foreach (var t in targets) t.Tick(3f);
                break;
            case HoverGardenTool.StasisHourglass:
                float freezeDur = cfg != null && cfg.stasisSeconds > 0f ? cfg.stasisSeconds : 4f;
                foreach (var e in enemies)
                    if (e != null && e.Zombie != null) e.Zombie.SetFreeze(freezeDur);
                break;
            case HoverGardenTool.HarvestFestival:
                foreach (var p in plants.ToList()) p?.Tick(10f);
                break;
            case HoverGardenTool.CopyScroll:
                if (targets.Count > 0 && targets[0].Plant != null)
                    TryStorePlant(new HoverGardenCardData { id = Guid.NewGuid().ToString("N"), kind = targets[0].Data?.kind ?? HoverGardenKind.Combat, plant = (PlantType)targets[0].Plant.thePlantType, quality = targets[0].Data?.quality ?? 1 });
                break;
            case HoverGardenTool.HealingRain:
                float ratio = cfg != null && cfg.healingRainRatio > 0f ? cfg.healingRainRatio : 0.4f;
                foreach (var t in targets)
                    if (t.Plant != null) t.Plant.Recover(Mathf.Max(20, Mathf.RoundToInt(t.Plant.thePlantMaxHealth * ratio)));
                break;
        }
        Run.tools?.Remove(item);
        RefreshDock();
        RefreshPlantIndicators();
        return true;
    }
}
