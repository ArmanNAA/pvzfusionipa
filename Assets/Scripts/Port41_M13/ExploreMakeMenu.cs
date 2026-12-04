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
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class ExploreMakeMenu : BaseMenu
{
    public static ExploreMakeMenu Instance;
    public PlantType from1;
    public PlantType from2;
    public PlantType thePlantType;
    public List<TextMeshProUGUI> titleName = new List<TextMeshProUGUI>();
    public RectTransform plantViewContent;
    [Header("预选植物")]
    public GameObject plantView;
    public List<RectTransform> selectPlantHeads = new List<RectTransform>();
    [Header("场景设置")]
    public PlantType selectedPlantType;
    public GameObject sceneView;
    public List<ExploreGrid> exploreGrids = new List<ExploreGrid>();
    public ExploreMakeSceneButton currentSelectScene;
    [Header("关卡设置")]
    public GameObject levelView;
    public TMP_InputField setSun;
    public TMP_InputField setWave;
    public TMP_InputField setZombieHealth;
    public TMP_InputField setZombieSpeed;
    public TMP_InputField setGloveCD;
    public TMP_InputField setConveyTime;
    public TMP_InputField setFirstWaveTime;
    public TMP_InputField setWaveInterval;
    public TMP_InputField setTip;
    public Toggle setConvey;
    [Header("出怪设置")]
    public GameObject zombieView;
    public RectTransform zombieViewContent;
    public RectTransform selectedZombieContent;
    public LevelData levelData;
    public LevelData originalData;
    private GameObject currentView;
    private readonly List<PlantType> startingCards = new List<PlantType>();
    private Image clearPlantImage;

    public ExploreMakeMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        foreach (var tb in GetComponentsInChildren<TheButton>(true))
        {
            if (tb == null || tb.GetComponent<Graphic>() != null) continue;
            var img = tb.gameObject.AddComponent<Image>();
            img.color = Color.clear;
            img.raycastTarget = true;
            tb.image = img;
            foreach (var g in tb.GetComponentsInChildren<Graphic>(true))
                if (g != img) g.raycastTarget = false;
            UISafeAreaAdapter.EnsureTouchTarget(img);
        }
    }
    protected override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    public void ClearRecord()
    {
        if (GameAPP.gameLevelCompleted != null && (int)thePlantType >= 0 && (int)thePlantType < GameAPP.gameLevelCompleted.Length)
            GameAPP.gameLevelCompleted[(int)thePlantType] = false;
        GameAPP.exploreLevelCompleted.Remove((int)thePlantType);
        SaveInfo.Instance?.SavePlayerData();
        InGameText.Instance?.ShowText("已清除该关卡通关记录", 2.5f, -400f);
    }
    public void DeleteLevel()
    {
        if (!ExploreDataManager.DeleteLocalData(thePlantType))
        {
            InGameText.Instance?.ShowText("未能删除自定义探索关卡", 2.5f, -400f);
            return;
        }
        InGameText.Instance?.ShowText("已删除自定义探索关卡", 2.5f, -400f);
    }
    public void EnterAlmanacToSelectPlant()
    {
        bool editingBank = plantView != null && plantView.activeInHierarchy;
        var prefab = Resources.Load<GameObject>("ui/prefabs/AlmanacPlantMenu");
        if (PushPrefab(prefab) is AlmanacPlantMenu almanac)
        {
            almanac.SetEventSelection(pt =>
            {
                if (editingBank) AddStartingCard(pt);
                else SetSelectedPlantType(pt);
                return true;
            });
        }
    }

    private void InitScenePlantControls()
    {
        var selectPlant = sceneView != null ? sceneView.transform.Find("SelectPlant") as RectTransform : null;
        if (selectPlant == null || !selectPlant.TryGetComponent<Image>(out var sourceImage)) return;
        var sourceLabel = selectPlant.Find("text")?.GetComponent<TextMeshProUGUI>();
        if (sourceLabel == null) return;

        var rect = EvolutionCardPanel.MakeRect("ClearPlant", selectPlant.parent);
        rect.gameObject.layer = selectPlant.gameObject.layer;
        rect.anchorMin = new Vector2(selectPlant.anchorMax.x, selectPlant.anchorMin.y);
        rect.anchorMax = new Vector2(2f * selectPlant.anchorMax.x - selectPlant.anchorMin.x, selectPlant.anchorMax.y);
        rect.pivot = selectPlant.pivot;
        rect.sizeDelta = selectPlant.sizeDelta;
        rect.anchoredPosition = selectPlant.anchoredPosition + Vector2.right * 16f;
        clearPlantImage = rect.gameObject.AddComponent<Image>();
        clearPlantImage.sprite = sourceImage.sprite;
        clearPlantImage.type = sourceImage.type;

        var label = Instantiate(sourceLabel, rect, false);
        label.text = "清空植物";
        label.raycastTarget = false;
        Round17MenuBindings.Bind(rect.gameObject, () => SetSelectedPlantType(PlantType.Nothing));
        SetSelectedPlantType(selectedPlantType);

        var hint = selectPlant.Find("text_1")?.GetComponent<TextMeshProUGUI>();
        if (hint != null)
        {
            hint.text = "点按草坪种植，再点同种植物即可清除。\n选择「清空植物」，再点按格子清除。";
            hint.raycastTarget = false;
        }
    }

    private void SetSelectedPlantType(PlantType type)
    {
        selectedPlantType = type;
        if (clearPlantImage != null)
            clearPlantImage.color = type == PlantType.Nothing ? new Color(0.65f, 1f, 0.72f) : Color.white;
    }

    private void GetLevelSetting()
    {
        if (levelData == null) levelData = new LevelData();
        if (setSun != null && int.TryParse(setSun.text, out int sun)) levelData.theSun = Math.Max(0, sun);
        if (setWave != null && int.TryParse(setWave.text, out int w)) levelData.maxWave = Math.Max(1, w);
        if (setZombieHealth != null && float.TryParse(setZombieHealth.text, out float zh)) levelData.zombieHealthMultiplier = Math.Max(0.1f, zh);
        if (setZombieSpeed != null && float.TryParse(setZombieSpeed.text, out float zs)) levelData.zombieSpeedAdder = zs;
        if (setGloveCD != null && float.TryParse(setGloveCD.text, out float gcd)) levelData.gloveCD = Math.Max(0f, gcd);
        if (setConveyTime != null && float.TryParse(setConveyTime.text, out float ct)) levelData.convayTimer = Math.Max(0.2f, ct);
        if (setFirstWaveTime != null && float.TryParse(setFirstWaveTime.text, out float ft)) levelData.firstWaveCountdown = Math.Max(1f, ft);
        if (setWaveInterval != null && float.TryParse(setWaveInterval.text, out float wi)) levelData.nextWaveInterval = Math.Max(1f, wi);
        if (setTip != null) levelData.tips = setTip.text ?? string.Empty;
        if (setConvey != null) levelData.convay = setConvey.isOn;
        if (currentSelectScene != null) levelData.sceneType = currentSelectScene.sceneType;

        levelData.usePlant = new List<PlantType>(startingCards);

        // The scene tab can be hidden when the player saves or tests the level.
        levelData.prePlant = (exploreGrids ?? Enumerable.Empty<ExploreGrid>())
            .Where(grid => grid != null && grid.enabled && grid.gameObject.activeSelf && grid.plantData != null)
            .SelectMany(grid => grid.plantData)
            .Where(plant => plant != null && plant.thePlantType != PlantType.Nothing &&
                (int)plant.thePlantType >= 0 && GameAPP.plantPrefab[(int)plant.thePlantType] != null)
            .ToList();
    }
    internal void AddStartingCard(PlantType type)
    {
        if (selectPlantHeads == null || startingCards.Count >= selectPlantHeads.Count) return;
        startingCards.Add(type);
        RefreshStartingCards();
    }

    private void RefreshStartingCards()
    {
        if (selectPlantHeads == null) return;
        for (int i = 0; i < selectPlantHeads.Count; i++)
        {
            var slot = selectPlantHeads[i];
            if (slot == null) continue;
            var child = slot.Find("StartingCard");
            if (i >= startingCards.Count)
            {
                if (child != null) child.gameObject.SetActive(false);
                continue;
            }
            var rect = child as RectTransform ?? EvolutionCardPanel.MakeRect("StartingCard", slot);
            InGameHudControls.Stretch(rect);
            rect.gameObject.SetActive(true);
            var icon = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            icon.sprite = Round17MenuBindings.GetPlantPortrait((int)startingCards[i]);
            icon.preserveAspect = true;
            var button = rect.GetComponent<Button>() ?? rect.gameObject.AddComponent<Button>();
            button.targetGraphic = icon;
            button.onClick.RemoveAllListeners();
            int index = i;
            button.onClick.AddListener(() =>
            {
                startingCards.RemoveAt(index);
                RefreshStartingCards();
            });
        }
    }

    private void InitCards()
    {
        if (plantViewContent == null) return;
        bool hasPlantButtons = false;
        foreach (PlantType pt in Enum.GetValues(typeof(PlantType)))
        {
            if ((int)pt < 0) continue;
            var btn = plantViewContent.Find(pt.ToString())?.GetComponent<Button>();
            if (btn != null)
            {
                hasPlantButtons = true;
                var captured = pt;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => AddStartingCard(captured));
            }
        }
        foreach (var card in plantViewContent.GetComponentsInChildren<TheCard>(true))
        {
            hasPlantButtons = true;
            card.clickEvent = new UnityEvent<TheCard>();
            card.clickEvent.AddListener(picked => AddStartingCard(picked.thePlantType));
        }
        if (hasPlantButtons) return;

        var template = Resources.Load<GameObject>("ui/cards/prefab/TheCard")?.GetComponent<TheCard>();
        if (template == null) return;
        foreach (int id in GameAPP.plantPrefab.GetRegisteredIds())
        {
            if (GameAPP.plantPrefab[id] == null) continue;
            var type = (PlantType)id;
            var card = Instantiate(template, plantViewContent, false);
            card.name = type.ToString();
            card.SetIcon(type);
            card.clickEvent = new UnityEvent<TheCard>();
            card.clickEvent.AddListener(_ => AddStartingCard(type));
            card.gameObject.SetActive(true);
        }
        if (plantViewContent.TryGetComponent<GridLayoutGroup>(out _))
        {
            var sizeFitter = plantViewContent.GetComponent<ContentSizeFitter>()
                ?? plantViewContent.gameObject.AddComponent<ContentSizeFitter>();
            sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
    }
    public void InitMenu()
    {
        if (titleName != null)
        {
            string title = Lawnf.GetName(thePlantType);
            foreach (var t in titleName) if (t != null) t.text = title;
        }
        OriginalSettings();
    }
    private void InitZombieButtons()
    {
        if (zombieViewContent == null) return;
        var template = zombieViewContent.GetComponentInChildren<ExploreMakeZombieButton>(true);
        if (template == null) return;
        template.gameObject.SetActive(false);

        int rowCount = 0;
        foreach (int id in GameAPP.zombiePrefab.GetRegisteredIds())
        {
            if (id < 0 || GameAPP.zombiePrefab[id] == null) continue;
            var row = Instantiate(template, zombieViewContent, false);
            row.theZombieType = (ZombieType)id;
            row.name = row.theZombieType.ToString();

            var iconRect = EvolutionCardPanel.MakeRect("ZombieIcon", row.transform);
            iconRect.gameObject.layer = row.gameObject.layer;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(31f, 0f);
            iconRect.sizeDelta = new Vector2(48f, 48f);
            var icon = iconRect.gameObject.AddComponent<Image>();
            icon.sprite = EvolutionZombieIndex.GetPortrait(id);
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            if (row.sceneText != null)
            {
                row.sceneText.text = $"{Lawnf.GetName(row.theZombieType)} ({id})";
                var nameRect = row.sceneText.rectTransform;
                nameRect.anchorMin = Vector2.zero;
                nameRect.anchorMax = Vector2.one;
                nameRect.offsetMin = new Vector2(60f, 4f);
                nameRect.offsetMax = new Vector2(-8f, -4f);
            }
            row.gameObject.SetActive(true);
            rowCount++;
        }

        if (zombieViewContent.TryGetComponent<GridLayoutGroup>(out var layout))
        {
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 1;
            float height = layout.padding.vertical + rowCount * layout.cellSize.y +
                Mathf.Max(0, rowCount - 1) * layout.spacing.y;
            zombieViewContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }
    }
    private void OriginalSettings()
    {
        if (levelData == null || (levelData.maxWave <= 0 && (levelData.prePlant?.Count ?? 0) == 0))
        {
            var saved = ExploreDataManager.GetLevelData(thePlantType);
            levelData = saved == null ? new LevelData() : JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(saved));
        }
        startingCards.Clear();
        if (levelData.usePlant != null) startingCards.AddRange(levelData.usePlant);
        RefreshStartingCards();
        SetUIText(levelData);
        if (exploreGrids == null) return;
        var placements = (levelData.prePlant ?? Enumerable.Empty<PrePlantData>())
            .Where(plant => plant != null && plant.thePlantType != PlantType.Nothing)
            .ToLookup(plant => new Vector2Int(plant.theColumn, plant.theRow));
        foreach (var grid in exploreGrids)
        {
            if (grid == null) continue;
            grid.menu = this;
            grid.plantData = placements[grid.box].ToList();
            RefreshGridPortraits(grid);
        }
    }

    internal static void RefreshGridPortraits(ExploreGrid grid)
    {
        grid.images ??= new List<Image>();
        int slots = Mathf.Clamp(grid.plantData?.Count ?? 0, 1, 4);
        while (grid.images.Count < slots)
        {
            var rect = EvolutionCardPanel.MakeRect("Plant portrait", grid.transform);
            rect.anchorMin = new Vector2(grid.images.Count / (float)slots, 0f);
            rect.anchorMax = new Vector2((grid.images.Count + 1) / (float)slots, 1f);
            rect.offsetMin = new Vector2(4f, 4f);
            rect.offsetMax = new Vector2(-4f, -4f);
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            grid.images.Add(image);
        }
        for (int i = 0; i < grid.images.Count; i++)
        {
            var image = grid.images[i];
            if (image == null) continue;
            if (image.transform.parent == grid.transform && image.name == "Plant portrait")
            {
                image.rectTransform.anchorMin = new Vector2(i / (float)slots, 0f);
                image.rectTransform.anchorMax = new Vector2((i + 1) / (float)slots, 1f);
            }
            var portrait = i < (grid.plantData?.Count ?? 0) && grid.plantData[i] != null
                ? Round17MenuBindings.GetPlantPortrait((int)grid.plantData[i].thePlantType) : null;
            image.sprite = portrait;
            image.preserveAspect = true;
            image.enabled = portrait != null;
            image.gameObject.SetActive(portrait != null);
        }
    }
    public void SaveData(bool test)
    {
        GetLevelSetting();
        levelData.level = thePlantType;
        SaveDraft(test);
    }

    private bool SaveDraft(bool test)
    {
        if (!ExploreDataManager.SaveData(levelData))
        {
            InGameText.Instance?.ShowText("探索关卡未能保存", 2f, -400f);
            return false;
        }
        InGameText.Instance?.ShowText(test ? "已保存并进入测试" : "已保存探索关卡", 2f, -400f);
        return true;
    }
    private void SetUIText(LevelData data)
    {
        if (data == null) return;
        if (setSun != null) setSun.text = data.theSun.ToString();
        if (setWave != null) setWave.text = data.maxWave.ToString();
        if (setZombieHealth != null) setZombieHealth.text = data.zombieHealthMultiplier.ToString("0.##");
        if (setZombieSpeed != null) setZombieSpeed.text = data.zombieSpeedAdder.ToString("0.##");
        if (setGloveCD != null) setGloveCD.text = data.gloveCD.ToString("0.##");
        if (setConveyTime != null) setConveyTime.text = data.convayTimer.ToString("0.##");
        if (setFirstWaveTime != null) setFirstWaveTime.text = data.firstWaveCountdown.ToString("0.##");
        if (setWaveInterval != null) setWaveInterval.text = data.nextWaveInterval.ToString("0.##");
        if (setTip != null) setTip.text = data.tips ?? string.Empty;
        if (setConvey != null) setConvey.isOn = data.convay;
    }
    private void Start()
    {
        InitScenePlantControls();
        InitCards();
        InitZombieButtons();
    }
    public void TextLevel()
    {
        GetLevelSetting();
        if (levelData == null) return;
        levelData.level = thePlantType;
        string title = Lawnf.GetName((int)thePlantType);
        string json = JsonUtility.ToJson(levelData);
        if (!LevelLoader.TryRead(json, title, LevelSource.Explore, out var entry, out var error))
        {
            InGameText.Instance?.ShowText(error, 3f, -400f);
            return;
        }
        if (!SaveDraft(true)) return;
        LevelManager.Active();
        LevelManager.registry.RegisterDynamicLevel(entry.Data);
        CursorChange.SetDefaultCursor();
        UIMgr.EnterGame((int)LevelType.Explore, (int)thePlantType);
    }
    public void UpdateContentSize()
    {
        if (selectedZombieContent != null)
        {
            int cnt = selectedZombieContent.childCount;
            selectedZombieContent.sizeDelta = new Vector2(selectedZombieContent.sizeDelta.x, Mathf.Max(120f, cnt * 48f));
        }
    }
    public void ViewLevel()
    {
        if (currentView != null) currentView.SetActive(false);
        currentView = levelView;
        if (currentView != null) currentView.SetActive(true);
    }
    public void ViewPlant()
    {
        if (currentView != null) currentView.SetActive(false);
        currentView = plantView;
        if (currentView != null) currentView.SetActive(true);
    }
    public void ViewScene()
    {
        if (currentView != null) currentView.SetActive(false);
        currentView = sceneView;
        if (currentView != null) currentView.SetActive(true);
    }
    public void ViewZombie()
    {
        if (currentView != null) currentView.SetActive(false);
        currentView = zombieView;
        if (currentView != null) currentView.SetActive(true);
    }
}
