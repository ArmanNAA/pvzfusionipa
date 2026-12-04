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

public class HoverGardenInterface : BaseMenu
{
    public class Indicator
    {
    public RectTransform Rect;
    public Image Icon;
    public TextMeshProUGUI Label;
    
    public Indicator() { }
    
    }

    public class WorkView
    {
    public RectTransform Rect;
    public Image Fill;
    public TextMeshProUGUI Label;
    
    public WorkView() { }
    
    }

    public HoverGardenManager Owner;
    public RectTransform PlayArea;
    public RectTransform ShopSidebar;
    public RectTransform HeaderArea;
    public Canvas HeaderCanvas;
    public Canvas LeftCanvas;
    public Sprite PanelSprite;
    public RectTransform ShovelSlot;
    public RectTransform GloveSlot;
    public Material LightTextMaterial;
    public TheButton SellInventoryButton;
    public TheButton BlacklistButton;
    public TextMeshProUGUI EmptyStageTools;
    public RectTransform DisabledNativeControls;
    public Canvas SurroundCanvas;
    public int SurroundSortingOrder;
    public RectTransform[] ShopPages;
    public TheButton[] ShopTabs;
    public ScrollRect ShopScroll;
    public Product[] Products;
    public Product[] SpecialProducts;
    public TextMeshProUGUI ShopBalance;
    public TextMeshProUGUI ShopHint;
    public TextMeshProUGUI GardenHud;
    public TheButton HelpButton;
    public TheButton EmergencyButton;
    public float CameraSize;
    public Vector2 SceneCenter;
    public Vector2 SceneSize;
    public Color SelectedShopColor;
    public RectTransform ToolDock;
    public RectTransform OwnedItems;
    public RectTransform RecycleArea;
    public TheButton ShopButton;
    public TheButton ResearchButton;
    public TextMeshProUGUI ResearchLabel;
    public TheButton ToolsButton;
    public TheButton PlantsButton;
    public TheButton PreviousButton;
    public TheButton NextButton;
    public TheButton UpgradeButton;
    public TextMeshProUGUI DockHint;
    public TextMeshProUGUI UpgradeLabel;
    public TextMeshProUGUI EmptyItems;
    public TextMeshProUGUI EmptyPlants;
    public TextMeshProUGUI RecycleLabel;
    public HoverGardenDragItem[] DockItems;
    public HoverGardenDragItem[] ReaderBadges;
    public HoverGardenDragItem[] PotBadges;
    public Indicator[] CoffeeIndicators;
    public Indicator[] NurseryIndicators;
    public Indicator[] QualityIndicators;
    public WorkView[] WorkFeedback;
    public Image DragGhost;
    public Image ReaderDropTarget;
    public Image CellDropTarget;
    public Image AreaDropTarget;
    public Sprite[] ToolIcons;
    public Material InfoCardTextMaterial;
    public Color InfoCardInkColor;
    public Color InfoCardPaperColor;
    public Color WorkingColor;
    public Color PausedColor;
    private Camera sceneCamera;
    private Vector3 previousCameraPosition;
    private float previousCameraSize;
    private Vector2 layoutScreenSize;
    private Rect layoutArea;
    private readonly Vector3[] playAreaCorners;
    private RectTransform nativeShovel;
    private RectTransform nativeGlove;
    private bool aligningNativeTools;

    public HoverGardenInterface()
    {
    }
    public void Bind(HoverGardenManager manager)
    {
        Owner = manager;
        BackEmptyInspector();
        RefreshBalances();
        RefreshShopProducts();
    }

    private void BackEmptyInspector()
    {
        var panel = transform.Find("SceneSurround/Left");
        var backing = panel != null ? panel.parent.Find("Inspector backing") : null;
        if (backing != null) Destroy(backing.gameObject);
    }

    public override void OnBackEnter()
    {
        RefreshBalances();
        RefreshShopProducts();
    }

    internal void RefreshShopProducts()
    {
        var config = HoverGardenConfig.Instance;
        if (config == null) return;
        foreach (var product in (Products ?? Array.Empty<Product>()).Concat(SpecialProducts ?? Array.Empty<Product>()))
        {
            if (product == null) continue;
            int quality = Mathf.Clamp(product.Quality, 1, 5);
            int tool = (int)product.Tool;
            if (product.Name != null)
            {
                string prefix = quality == 1 ? "普通" : quality == 5 ? "七彩" : config.QualityName(quality);
                product.Name.text = prefix + (product.Tool == HoverGardenTool.Pot ? "花盆" : HoverGardenManager.ToolName(product.Tool));
            }
            if (product.Tool == HoverGardenTool.Pot || product.Tool == HoverGardenTool.Reader || product.Tool == HoverGardenTool.Coffee)
            {
                FitProductLabel(product.Name, 30f, 26f, false);
                FitProductLabel(product.Description, 2f, 32f, true);
                FitProductLabel(product.Price, -26f, 22f, false);
            }
            if (product.Icon != null)
            {
                if (ToolIcons != null && tool >= 0 && tool < ToolIcons.Length && ToolIcons[tool] != null)
                    product.Icon.sprite = ToolIcons[tool];
                product.Icon.preserveAspect = true;
            }
            if (config.qualityColors != null && quality <= config.qualityColors.Length)
            {
                Color swatch = config.qualityColors[quality - 1];
                if (product.QualityMark != null) product.QualityMark.color = swatch;
                if (product.Icon != null && product.Tool == HoverGardenTool.Pot)
                    product.Icon.color = Color.Lerp(Color.white, swatch, .62f);
            }
        }
    }
    private static void FitProductLabel(TextMeshProUGUI label, float y, float height, bool wrap)
    {
        if (label == null) return;
        var rect = label.rectTransform;
        rect.anchoredPosition = new Vector2(-2f, y);
        rect.sizeDelta = new Vector2(152f, height);
        label.margin = Vector4.zero;
        label.enableWordWrapping = wrap;
        if (!label.enableAutoSizing) label.fontSizeMax = label.fontSize;
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Min(14f, label.fontSizeMax);
    }

    public void RefreshBalances()
    {
        var run = Owner?.Run;
        if (run == null) return;
        if (ShopBalance != null) ShopBalance.text = $"阳光 {Mathf.Max(0, run.totalSun - run.spentSun):0}";
        if (GardenHud != null) GardenHud.text = $"波次 {run.wave}　基地生命 {run.health}";
        if (ResearchLabel != null) ResearchLabel.text = $"研究 {run.researchPoints}";
    }
    internal bool FitCompactControl(Graphic graphic)
    {
        // The dock's two rows and sidebar's emergency strip occupy adjacent slots.
        // Their touch regions cannot use the shared outward padding.
        if (graphic != ToolsButton?.HitGraphic && graphic != PlantsButton?.HitGraphic
            && graphic != PreviousButton?.HitGraphic && graphic != NextButton?.HitGraphic
            && graphic != ResearchButton?.HitGraphic && graphic != HelpButton?.HitGraphic
            && graphic != EmergencyButton?.HitGraphic)
            return false;
        graphic.raycastPadding = Vector4.zero;
        return true;
    }

    protected override void Awake()
    {
        base.Awake();
        InitializeGardenView();
    }

    private void Start() => InitializeGardenView();

    private void InitializeGardenView()
    {
        RefreshShopProducts();
        if (Application.isPlaying && Board.Instance == null)
            GardenTouchSession.Attach(this, GardenTouchScene.Hover);
        if (Application.isMobilePlatform || IOSDisplayAdapter.UsesLetterbox)
        {
            foreach (var hint in GetComponentsInChildren<TMP_Text>(true))
            {
                string source = EnglishRuntimeTranslator.SourceText(hint);
                if (source != null && source.Contains("鼠标悬停使植物工作"))
                    hint.text = source.Replace("鼠标悬停使植物工作", "选择底栏植物或道具后，轻点草坪格子放置");
            }
        }
    }
    private void AlignNativeTool(RectTransform tool, RectTransform slot)
    {
        if (tool == null || slot == null) return;
        tool.position = slot.position;
    }
    private void AlignNativeTools()
    {
        if (aligningNativeTools) return;
        aligningNativeTools = true;
        try
        {
            if (nativeShovel != null && ShovelSlot != null) AlignNativeTool(nativeShovel, ShovelSlot);
            if (nativeGlove != null && GloveSlot != null) AlignNativeTool(nativeGlove, GloveSlot);
        }
        finally { aligningNativeTools = false; }
    }
    public void BindSceneCamera()
    {
        RefreshSceneCamera();
    }
    private bool NativeToolAligned(RectTransform tool, RectTransform slot)
    {
        return tool == null || slot == null || Vector3.Distance(tool.position, slot.position) < 1f;
    }
    protected override void OnDestroy()
    {
        RestoreSceneCamera();
        base.OnDestroy();
    }
    public override void OnExit()
    {
        RestoreSceneCamera();
        CancelGardenInput();
        if (Owner != null) Owner.OnInterfaceMenuExit(this);
        CursorChange.SetDefaultCursor();
        base.OnExit();
    }
    public override void OnHide()
    {
        CancelGardenInput();
        CursorChange.SetDefaultCursor();
        base.OnHide();
    }

    private void CancelGardenInput()
    {
        GetComponent<GardenTouchSession>()?.CancelInput();
        if (Owner == null) return;
        Owner.CancelHeldPlacement(true);
        Owner.CancelVisualDrag();
        Owner.ClearFocus();
    }
    public void RefreshSceneCamera()
    {
        AlignNativeTools();
    }
    public void RestoreSceneCamera()
    {
        if (sceneCamera != null && previousCameraSize > 0f)
        {
            sceneCamera.transform.position = previousCameraPosition;
            sceneCamera.orthographicSize = previousCameraSize;
            sceneCamera = null;
        }
    }
}
