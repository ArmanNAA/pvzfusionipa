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

public class PlantDataMenu : BaseMenu
{
    public sealed class MaterialCardState
    {
    public TravelRogueCardData card;
    public TravelRoguePlantData snapshot;
    
    public MaterialCardState() { }
    
    }

    private static readonly Color modernHeading;
    private static readonly Color modernBody;
    private static readonly Color modernDetail;
    public Plant plant;
    [SerializeField]
    private TMP_FontAsset infoFont;
    [SerializeField]
    private Material infoMaterial;
    [SerializeField]
    private UIButton buttonTemplate;
    [SerializeField]
    private Scrollbar scrollbarTemplate;
    [SerializeField]
    private float scrollSensitivity;
    private Toggle dieMeansLose;
    private Toggle uncrashable;
    private TravelRogueTooltip infoTooltip;
    private PlantInfoHover hoveredInfoIcon;
    private GameObject modernView;
    private Canvas modernCanvas;
    private RectTransform modernPanel;
    private RectTransform modernStats;
    private RectTransform modernMaterials;
    private ScrollRect modernStatsScroll;
    private ScrollRect modernMaterialsScroll;
    private UIButton modernStatsTab;
    private UIButton modernMaterialsTab;
    private readonly Dictionary<UIButton, Vector2> modernButtonPositions = new Dictionary<UIButton, Vector2>();
    private Sprite modernFrameSprite;
    private Sprite modernButtonSprite;
    private Sprite modernActiveSprite;
    private bool layoutEditing;
    private Board owningBoard;

    public PlantDataMenu()
    {
    }
private RectTransform AddMaterialEquipmentRow(Transform parent, string label, List<TravelRogueEquipmentId> equipment, List<string> sources, List<string> ultimate, PlantType type = (PlantType)(-1), int quality = 1)
    {
        var row = ModernRect("MaterialRow", parent, new[] { typeof(HorizontalLayoutGroup) });
        ModernHeight(row, 52f);
        if ((int)type >= 0)
        {
            var icon = NewMaterialIcon(row, "MatIcon");
            SetMaterialPlantIcon(icon, type, quality, 44f);
        }
        string eqText = MaterialEquipmentNames(equipment, sources, ultimate);
        string full = string.IsNullOrEmpty(eqText) ? label : $"{label}\n{eqText}";
        ModernText("Label", row, full, 15, Color.white);
        return row;
    }
private void BindInfoIcon(Image icon, string title, string body)
    {
        if (icon == null) return;
        var hover = icon.GetComponent<PlantInfoHover>();
        if (hover == null)
        {
            hover = icon.gameObject.AddComponent<PlantInfoHover>();
        }
        hover.Configure(this, title, body);
    }
private void BuildModernMaterials(TravelRoguePlantData data)
    {
        if (modernMaterials == null) return;
        for (int i = modernMaterials.childCount - 1; i >= 0; i--)
            Destroy(modernMaterials.GetChild(i).gameObject);
        if (data == null || data.materials == null || data.materials.Count == 0)
        {
            ModernText("Empty", modernMaterials, "暂无合成/同步素材记录", 18, new Color(0.8f, 0.8f, 0.8f));
            return;
        }
        var cards = MaterialCards();
        for (int i = 0; i < data.materials.Count; i++)
        {
            var mat = data.materials[i];
            if (mat == null) continue;
            string label = MaterialSyncDescription(data, mat, cards);
            PlantType pt = mat.path != null && mat.path.Count > 0 ? mat.path[0] : (PlantType)(-1);
            AddMaterialEquipmentRow(modernMaterials, label, mat.equipment, mat.equipmentSources, mat.ultimateSources, pt, mat.quality);
        }
    }
private void BuildModernOverview(RectTransform sidebar)
    {
        if (sidebar == null || plant == null) return;
        string pName = AlmanacMgr.GetPlantName(plant.thePlantType);
        var title = ModernText("Title", sidebar, pName, 28, Color.white, true);
        ModernHeight(title.rectTransform, 48f);
        var tr = plant.GetComponent<TravelRoguePlant>();
        int quality = tr?.data != null ? Mathf.Clamp(tr.data.quality, 1, 6) : 1;
        var icon = NewMaterialIcon(sidebar, "PlantIcon");
        SetMaterialPlantIcon(icon, (PlantType)plant.thePlantType, quality, 64f);
        var position = ModernText("Pos", sidebar, $"({plant.thePlantColumn + 1}, {plant.thePlantRow + 1})",
            20, new Color(0.9f, 0.85f, 0.72f));
        ModernHeight(position.rectTransform, 36f);
    }
private void BuildModernStats()
    {
        if (modernStats == null) return;
        for (int i = modernStats.childCount - 1; i >= 0; i--)
            Destroy(modernStats.GetChild(i).gameObject);
        string[] lines = GetPlantInfo().Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < lines.Length; i++)
        {
            var label = ModernText($"Stat_{i}", modernStats, lines[i], 24, Color.white);
            ModernHeight(label.rectTransform, 44f);
        }
    }
private void FitModernPanel()
    {
        if (modernPanel == null || !(transform is RectTransform rt)) return;
        Rect r = rt.rect;
        if (r.width <= 1f || r.height <= 1f) return;
        if (modernStatsScroll != null && modernStatsScroll.transform is RectTransform st)
            ModernStretch(st, 250f, 20f, 20f, 20f);
        if (modernMaterialsScroll != null && modernMaterialsScroll.transform is RectTransform mt)
            ModernStretch(mt, 250f, 20f, 20f, 20f);
    }
private string GetPlantInfo()
    {
        if (plant == null) return "无植物目标";
        var sb = new StringBuilder();
        string pName = AlmanacMgr.GetPlantName(plant.thePlantType);
        sb.AppendLine($"名称：{pName} (#{plant.thePlantType})");
        sb.AppendLine($"位置：第 {plant.thePlantRow + 1} 行，第 {plant.thePlantColumn + 1} 列");
        sb.AppendLine($"生命：{plant.thePlantHealth} / {plant.thePlantMaxHealth}");
        if (plant.shieldHealth > 0) sb.AppendLine($"护盾：{plant.shieldHealth}");
        int displayedAttack = plant.attackDamage;
        if (displayedAttack == 0 && TypeConfiguration.TryGetPlantAsset(plant.thePlantType, out var data)
            && data != null && data.HasStats && data.Data.attackDamage > 0)
            displayedAttack = Mathf.RoundToInt(data.Data.attackDamage * plant.GetDamageMultiplier());
        sb.AppendLine($"基础攻击力：{displayedAttack}");
        var extra = plant.GetExtraState();
        if (extra != null)
        {
            sb.AppendLine($"等级：Lv.{extra.theLevel + 1}  攻速加成：+{extra.attackSpeedAdder * 100f:0}%");
            if (extra.damageAdders.Count > 0)
            {
                float dmgSum = extra.damageAdders.Values.Sum();
                sb.AppendLine($"伤害增幅合计：{dmgSum * 100f:+0.0;-0.0;0}%");
            }
            if (extra.effects.Count > 0)
                sb.AppendLine($"附着效果：{string.Join("、", extra.effects.Keys)}");
        }
        return sb.ToString();
    }
public void HideInfoTooltip(PlantInfoHover icon = null)
    {
        if (icon != null && icon != hoveredInfoIcon) return;
        hoveredInfoIcon = null;
        if (infoTooltip != null)
            infoTooltip.Hide();
    }
private void InitDataFromPlant()
    {
        if (plant == null) return;
        if (dieMeansLose != null) dieMeansLose.isOn = false;
        if (uncrashable != null) uncrashable.isOn = plant.uncrashable;
    }
private void InitializeLayout(bool editing)
    {
        layoutEditing = editing;
        if (modernView == null)
        {
            modernView = new GameObject("ModernPlantDataView", typeof(RectTransform));
            modernView.transform.SetParent(transform, false);
            var rootRt = (RectTransform)modernView.transform;
            // The prefab retains a scaled authoring frame. The dynamic panel uses the camera viewport.
            UISafeAreaAdapter.Attach(gameObject).AttachViewportLayer(rootRt);
            modernPanel = ModernRect("Panel", modernView.transform, new[] { typeof(Image) });
            var panelBg = modernPanel.GetComponent<Image>();
            panelBg.color = new Color(0.14f, 0.11f, 0.08f, 0.94f);
            ModernStretch(modernPanel, 32f, 32f, 32f, 32f);
            var sidebar = ModernRect("Sidebar", modernPanel, new[] { typeof(VerticalLayoutGroup) });
            ModernPlace(sidebar, 16f, -16f, 220f, 440f);
            ModernVertical(sidebar, 10);
            BuildModernOverview(sidebar);
            modernStatsTab = ModernButton("StatsTab", sidebar, "属性详情", () => SelectModernPage(false));
            modernMaterialsTab = ModernButton("MaterialsTab", sidebar, "素材同步", () => SelectModernPage(true));
            ModernButton("AlmanacBtn", sidebar, "查看图鉴", LookInAlmanac);
            ModernButton("CloseBtn", sidebar, "关闭", PopMenu);
            modernStatsScroll = MakeModernScroll("StatsScroll", modernPanel, out modernStats);
            modernMaterialsScroll = MakeModernScroll("MaterialsScroll", modernPanel, out modernMaterials);
        }
        BuildModernStats();
        var tr = plant != null ? plant.GetComponent<TravelRoguePlant>() : null;
        BuildModernMaterials(tr != null ? tr.data : null);
        SelectModernPage(false);
        FitModernPanel();
    }
    private void LateUpdate()
    {
        FitModernPanel();
    }
public void LookInAlmanac()
    {
        HideInfoTooltip();
        if (plant == null) return;
        var prefab = Resources.Load<GameObject>("ui/prefabs/AlmanacPlantMenu");
        if (PushPrefab(prefab) is AlmanacPlantMenu almanac && almanac.window != null)
            almanac.window.InitWindow((PlantType)plant.thePlantType);
    }
private Toggle MakeEditToggle(Transform parent, string name, string label)
    {
        var rt = ModernRect(name, parent, new[] { typeof(Image), typeof(Toggle) });
        ModernHeight(rt, 36f);
        var tg = rt.GetComponent<Toggle>();
        ModernText("Label", rt, label, 16, Color.white);
        return tg;
    }
private static Sprite MakeModernButtonSprite(string path)
    {
        return string.IsNullOrEmpty(path) ? null : Resources.Load<Sprite>(path);
    }
private ScrollRect MakeModernScroll(string name, Transform parent, out RectTransform content)
    {
        var rootRt = ModernRect(name, parent, new[] { typeof(Image), typeof(ScrollRect), typeof(RectMask2D) });
        rootRt.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.04f, 0.7f);
        ModernStretch(rootRt, 250f, 20f, 20f, 20f);
        content = ModernRect("Content", rootRt, new[] { typeof(VerticalLayoutGroup), typeof(ContentSizeFitter) });
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = new Vector2(0f, -16f);
        content.sizeDelta = new Vector2(-40f, 0f);
        ModernVertical(content, 8);
        var fitter = content.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = rootRt.GetComponent<ScrollRect>();
        sr.viewport = rootRt;
        sr.content = content;
        sr.horizontal = false;
        sr.scrollSensitivity = scrollSensitivity > 0f ? scrollSensitivity : 25f;
        return sr;
    }
private static List<MaterialCardState> MaterialCards()
    {
        var result = new List<MaterialCardState>();
        var run = TravelRogueManager.Run;
        if (run?.cards == null) return result;
        for (int i = 0; i < run.cards.Count; i++)
        {
            var c = run.cards[i];
            if (c != null) result.Add(new MaterialCardState { card = c, snapshot = c.Snapshot() });
        }
        return result;
    }
private static string MaterialEquipmentNames(List<TravelRogueEquipmentId> equipment, List<string> sources, List<string> ultimate)
    {
        if (equipment == null || equipment.Count == 0) return string.Empty;
        var cfg = TravelRogueConfig.Instance;
        var names = new List<string>();
        for (int i = 0; i < equipment.Count; i++)
        {
            var data = cfg != null ? cfg.Equipment(equipment[i]) : null;
            names.Add(data != null && !string.IsNullOrEmpty(data.name) ? data.name : equipment[i].ToString());
        }
        return string.Join("、", names);
    }
private static string MaterialSyncDescription(TravelRoguePlantData data, TravelRoguePlantMaterial material, List<MaterialCardState> cards)
    {
        if (material == null) return string.Empty;
        string route = material.path != null && material.path.Count > 0
            ? string.Join(" → ", material.path.Select(p => Lawnf.GetName((int)p)))
            : "未知路线";
        string status = MaterialSyncStatus(data, material, cards.Count > 0 ? cards[0].snapshot : null, material.path?.FirstOrDefault() ?? (PlantType)(-1));
        return $"{route}  (Q{Mathf.Max(1, material.quality)})  {status}";
    }
private static string MaterialSyncStatus(TravelRoguePlantData data, TravelRoguePlantMaterial material, TravelRoguePlantData snapshot, PlantType type)
    {
        if (data == null || material == null || snapshot == null) return "未同步";
        return material.SameSnapshot(snapshot) ? "已同步" : "可同步";
    }
private UIButton ModernButton(string name, Transform parent, string label, UnityAction action)
    {
        var rt = ModernRect(name, parent, new[] { typeof(Image), typeof(UIButton) });
        ModernHeight(rt, 66f);
        var img = rt.GetComponent<Image>();
        img.color = new Color(0.32f, 0.24f, 0.16f, 1f);
        var btn = rt.GetComponent<UIButton>();
        btn.image = img;
        btn.clickEvent = new UnityEvent();
        if (action != null) btn.clickEvent.AddListener(action);
        var text = ModernText("Text", rt, label, 22, Color.white, true);
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        ModernStretch(text.rectTransform, 8f, 4f, 8f, 4f);
        return btn;
    }
private void ModernDivider(Transform parent, string name, float x, float y, float width, float height)
    {
        var rt = ModernRect(name, parent, new[] { typeof(Image) });
        rt.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.2f);
        ModernPlace(rt, x, y, width, height);
    }
private static void ModernHeight(RectTransform rect, float height)
    {
        if (rect == null) return;
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
        var le = rect.GetComponent<LayoutElement>();
        if (le == null)
        {
            le = rect.gameObject.AddComponent<LayoutElement>();
        }
        le.preferredHeight = height;
    }
private Image ModernImage(string name, Transform parent, Sprite sprite)
    {
        var rt = ModernRect(name, parent, new[] { typeof(Image) });
        var img = rt.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        return img;
    }
private static void ModernPlace(RectTransform rect, float x, float y, float width, float height)
    {
        if (rect == null) return;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }
private RectTransform ModernRect(string name, Transform parent, Type[] components)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent != null)
        {
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
        }
        if (components != null)
        {
            for (int i = 0; i < components.Length; i++)
                if (components[i] != null && go.GetComponent(components[i]) == null) go.AddComponent(components[i]);
        }
        return (RectTransform)go.transform;
    }
private static void ModernStretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        if (rect == null) return;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }
private TextMeshProUGUI ModernText(string name, Transform parent, string value, int size, Color color, bool bold = false)
    {
        var rt = ModernRect(name, parent, new[] { typeof(TextMeshProUGUI) });
        var tmp = rt.GetComponent<TextMeshProUGUI>();
        if (infoFont != null) tmp.font = infoFont;
        tmp.text = value ?? string.Empty;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        return tmp;
    }
private static void ModernVertical(RectTransform root, int spacing)
    {
        if (root == null) return;
        var v = root.GetComponent<VerticalLayoutGroup>();
        if (v == null)
        {
            v = root.gameObject.AddComponent<VerticalLayoutGroup>();
        }
        v.spacing = spacing;
        v.childControlWidth = true;
        v.childForceExpandWidth = true;
        v.childControlHeight = false;
        v.childForceExpandHeight = false;
    }
private static Image NewMaterialIcon(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        if (parent != null) go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.preserveAspect = true;
        return img;
    }
    protected override void OnDestroy()
    {
        HideInfoTooltip();
        base.OnDestroy();
    }
private void OnDisable()
    {
        HideInfoTooltip();
    }
public override void OnExit()
    {
        base.OnExit();
        SaveDataToPlant();
        HideInfoTooltip();
        var board = owningBoard != null ? owningBoard : plant != null ? plant.board : null;
        if (board != null && Board.Instance == board && GameAPP.theGameStatus == 1 && Time.timeScale == 0f)
        {
            Time.timeScale = Mathf.Max(0.1f, GameAPP.gameSpeed);
            GameAPP.theGameStatus = 0;
        }
    }
    public override void OnHide()
    {
        HideInfoTooltip();
        ResetModernButtons();
    }
    private void OnRectTransformDimensionsChange()
    {
        FitModernPanel();
    }
private void ResetModernButtons()
    {
        foreach (var kv in modernButtonPositions)
        {
            if (kv.Key != null && kv.Key.transform is RectTransform rt)
                rt.anchoredPosition = kv.Value;
        }
    }
private void SaveDataToPlant()
    {
        if (plant == null) return;
        if (uncrashable != null) plant.uncrashable = uncrashable.isOn;
    }
private void SelectModernPage(bool materials)
    {
        if (modernStatsScroll != null) modernStatsScroll.gameObject.SetActive(!materials);
        if (modernMaterialsScroll != null) modernMaterialsScroll.gameObject.SetActive(materials);
    }
private static void SetMaterialPlantIcon(Image icon, PlantType type, int quality, float width = 44)
    {
        if (icon == null) return;
        icon.rectTransform.sizeDelta = new Vector2(width, width);
        int id = (int)type;
        var prefab = GameAPP.prePlantPrefab[id];
        if (prefab == null) prefab = GameAPP.plantPrefab[id];
        var sr = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (sr != null && sr.sprite != null)
        {
            icon.sprite = sr.sprite;
            icon.preserveAspect = true;
            icon.enabled = true;
        }
        else
        {
            var bg = TravelRogueCardAppearance.Background(quality);
            if (bg != null) icon.sprite = bg;
        }
    }
public void ShowInfoTooltip(PlantInfoHover icon)
    {
        if (icon == null) return;
        hoveredInfoIcon = icon;
        if (infoTooltip == null) infoTooltip = TravelRogueTooltip.Create(transform);
        infoTooltip?.Show(icon.Title, icon.Body, icon.transform as RectTransform);
    }
private void Start()
    {
        owningBoard = plant != null ? plant.board : null;
        InitDataFromPlant();
        InitializeLayout(false);
    }
private void Update()
    {
        if (plant == null)
        {
            PopMenu();
            return;
        }
    }
}
