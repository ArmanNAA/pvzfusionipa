using System;
using System.Collections.Generic;
using System.Linq;
using PlantEvolution;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class M13ProgressionView : MonoBehaviour
{
    public const string EvolutionPrefabPath = "ui/prefabs/AdvantureEvolutionMenu";
    public const string TalentPrefabPath = "ui/prefabs/AdvantureStarMenu";
    private static M13ProgressionView current;
    private static readonly Color Surface = new Color32(32, 43, 43, 255);
    private static readonly Color Ink = new Color32(46, 54, 47, 255);
    private static readonly Color Highlight = new Color32(182, 218, 155, 255);
    private RectTransform safe;
    private Graphic selected;
    private Color selectedOriginal;
    private readonly List<Button> nodes = new List<Button>();

    public IReadOnlyList<Button> Nodes => nodes;
    public M13ZoomCanvas ZoomView { get; private set; }
    public TMP_Text DetailText { get; private set; }

    public static void AddMenuEntries(GameObject menu)
    {
        if (menu == null) return;
        var evolution = EvolutionCardPanel.CreateToggle(menu.transform, "进化路线", new Vector2(-24f, -124f), () => Open(false));
        var talents = EvolutionCardPanel.CreateToggle(menu.transform, "天赋树", new Vector2(-24f, -224f), () => Open(true));
        UISafeAreaAdapter.EnsureTouchTarget(evolution.targetGraphic);
        UISafeAreaAdapter.EnsureTouchTarget(talents.targetGraphic);
    }

    private static void Open(bool talents)
    {
        if (current != null) return;
        var surface = GameAPP.canvasUp != null ? GameAPP.canvasUp : GameAPP.canvas;
        if (surface == null) return;
        var prefab = Resources.Load<GameObject>(talents ? TalentPrefabPath : EvolutionPrefabPath);
        if (prefab == null) return;
        var menu = Instantiate(prefab, surface.transform, false);
        menu.name = prefab.name;
        Mount(menu, talents);
    }

    public static M13ProgressionView Mount(GameObject menu, bool talents)
    {
        if (menu == null || !(menu.transform is RectTransform)) return null;
        if (menu.TryGetComponent<M13ProgressionView>(out var existing)) return existing;
        var view = menu.AddComponent<M13ProgressionView>();
        current = view;
        view.Build(talents);
        return view;
    }

    private void Build(bool talents)
    {
        var authoredChildren = transform.Cast<Transform>().ToArray();
        if (TryGetComponent<UISafeAreaAdapter>(out var authoredAdapter)) authoredAdapter.enabled = false;
        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;
        UIModalInput.Attach(gameObject);
        var rootCanvas = GetComponent<Canvas>();
        if (rootCanvas == null) rootCanvas = gameObject.AddComponent<Canvas>();
        rootCanvas.overrideSorting = true;
        rootCanvas.sortingOrder = 31020;
        if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
        Stretch((RectTransform)transform, Vector2.zero, Vector2.one);

        var backdrop = EvolutionCardPanel.MakeRect("ProgressionBackdrop", transform);
        Stretch(backdrop, Vector2.zero, Vector2.one);
        backdrop.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.12f, 0.11f, 1f);
        safe = EvolutionCardPanel.MakeRect("ProgressionSafeArea", backdrop);
        Stretch(safe, Vector2.zero, Vector2.one);
        FitSafeArea();
        IOSDisplayAdapter.SafeAreaChanged += FitSafeArea;

        var title = EvolutionCardPanel.MakeRect("Title", safe);
        Stretch(title, new Vector2(0.04f, 0.91f), new Vector2(0.68f, 0.99f));
        EvolutionCardPanel.MakeText(title, talents ? "天赋树" : "进化路线", 40f, Color.white, TextAlignmentOptions.MidlineLeft);
        var back = EvolutionCardPanel.CreateToggle(safe, "返回", new Vector2(-24f, -24f), () => Destroy(gameObject));
        if (talents && TryGetComponent<AdvantureStarMenu>(out var talentMenu))
        {
            var balance = EvolutionCardPanel.MakeRect("Talent balance", safe);
            Stretch(balance, new Vector2(0.04f, 0.008f), new Vector2(0.68f, 0.065f));
            talentMenu.restStar = EvolutionCardPanel.MakeText(balance, "", 28f, Color.white, TextAlignmentOptions.MidlineLeft);
            talentMenu.UpdateStarText();

            var reset = EvolutionCardPanel.MakeRect("重置奖励", safe);
            Stretch(reset, new Vector2(0.72f, 0.008f), new Vector2(0.97f, 0.065f));
            var button = reset.gameObject.AddComponent<Button>();
            EvolutionCardPanel.StyleButton(button, "重置奖励", () =>
            {
                talentMenu.ResetAward();
                if (selected != null) selected.color = selectedOriginal;
                selected = null;
                DetailText.text = "点选节点查看详情";
            });
            UISafeAreaAdapter.EnsureTouchTarget(button.targetGraphic);
        }

        var viewport = EvolutionCardPanel.MakeRect("ProgressionViewport", safe);
        Stretch(viewport, new Vector2(0.04f, 0.07f), new Vector2(0.70f, 0.89f));
        viewport.gameObject.AddComponent<Image>().color = Surface;
        viewport.gameObject.AddComponent<RectMask2D>();
        ZoomView = viewport.gameObject.AddComponent<M13ZoomCanvas>();

        var inspector = EvolutionCardPanel.MakeRect("SelectionDetails", safe);
        Stretch(inspector, new Vector2(0.72f, 0.07f), new Vector2(0.97f, 0.89f));
        inspector.gameObject.AddComponent<Image>().color = new Color32(245, 240, 218, 255);
        var inset = EvolutionCardPanel.MakeRect("DetailsText", inspector);
        Stretch(inset, new Vector2(0.07f, 0.04f), new Vector2(0.93f, 0.95f));
        DetailText = EvolutionCardPanel.MakeText(inset, "点选节点查看详情", 32f, Ink, TextAlignmentOptions.TopLeft);
        DetailText.enableWordWrapping = true;

        var content = EvolutionCardPanel.MakeRect("Nodes", viewport);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 0.5f);
        if (talents) BuildTalents(content);
        else BuildRoutes(content);
        foreach (var child in authoredChildren)
            if (child != null && child.parent == transform) child.gameObject.SetActive(false);
        Canvas.ForceUpdateCanvases();
        UISafeAreaAdapter.EnsureTouchTarget(back.targetGraphic);
        ZoomView.Configure(content, talents ? 0.75f : 0.9f);
        if (!talents) ZoomView.SetView(new Vector2(ZoomView.PanLimits.x, -ZoomView.PanLimits.y), ZoomView.Zoom);
    }

    private void BuildTalents(RectTransform content)
    {
        var source = Resources.Load<TextAsset>("talent/TalentData");
        var data = source != null ? JsonUtility.FromJson<TalentDatas>(source.text)?.talentDatas : null;
        var menu = GetComponent<AdvantureStarMenu>();
        var authored = menu != null ? menu.talents : null;
        if (data == null || authored == null)
        {
            DetailText.text = "天赋数据暂不可用";
            return;
        }

        var byId = new Dictionary<int, TalentData>();
        foreach (var entry in data)
            if (entry != null) byId[entry.id] = entry;
        Canvas.ForceUpdateCanvases();
        Vector2 authoredSize = authored.rect.size;
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(authored);
        authored.SetParent(content, false);
        authored.anchorMin = authored.anchorMax = new Vector2(0.5f, 0.5f);
        authored.sizeDelta = authoredSize;
        authored.localRotation = Quaternion.identity;
        authored.localScale = Vector3.one;
        authored.anchoredPosition = -(Vector2)bounds.center;
        content.sizeDelta = Vector2.Max(new Vector2(920f, 820f), (Vector2)bounds.size + new Vector2(76f, 76f));
        foreach (var node in authored.GetComponentsInChildren<TalentNode>(true))
        {
            if (!byId.TryGetValue(node.id, out TalentData entry)) continue;
            if (node.nametextMesh != null) node.nametextMesh.text = entry.name;
            if (!node.TryGetComponent<Button>(out var button))
                button = node.gameObject.AddComponent<Button>();
            if (button.targetGraphic == null)
            {
                var mark = node.GetComponent<Graphic>();
                if (mark == null)
                {
                    var image = node.gameObject.AddComponent<Image>();
                    image.color = new Color(0.68f, 0.76f, 0.43f, 0.35f);
                    mark = image;
                }
                button.targetGraphic = mark;
            }
            button.targetGraphic.raycastTarget = true;
            foreach (var graphic in node.GetComponentsInChildren<Graphic>(true))
                if (graphic != null && graphic != button.targetGraphic) graphic.raycastTarget = false;
            Bind(button, $"{entry.name}\n\n{entry.description}\n\n消耗 {entry.cost}\n所需关卡 {(int)entry.needLevel}");
        }
    }

    private void BuildRoutes(RectTransform content)
    {
        var config = PlantEvolutionConfigLoader.LoadConfig();
        var rows = config?.plants?.Where(plant => plant?.value?.routes != null)
            .SelectMany(plant => plant.value.routes.Where(route => route?.stages != null)
                .Select(route => (plant.key, route))).ToArray();
        if (rows == null || rows.Length == 0)
        {
            DetailText.text = "没有可用的进化路线";
            return;
        }

        const float width = 224f, rowHeight = 118f;
        int columns = rows.Max(row => row.route.stages.Count);
        content.sizeDelta = new Vector2(240f + Mathf.Max(1, columns) * width, 36f + rows.Length * rowHeight);
        for (int row = 0; row < rows.Length; row++)
        {
            var (key, route) = rows[row];
            var caption = At(content, key, new Vector2(18f, -(row * rowHeight + 18f)), new Vector2(180f, 74f));
            var capText = EvolutionCardPanel.MakeText(caption, $"{PlantLabel(key)}\n{route.routeName}", 24f, Color.white, TextAlignmentOptions.MidlineLeft);
            capText.enableAutoSizing = true;
            capText.fontSizeMax = 24f;
            capText.fontSizeMin = 15f;
            for (int col = 0; col < route.stages.Count; col++)
            {
                var stage = route.stages[col];
                if (stage == null) continue;
                string name = PlantLabel(stage.plantType);
                var node = At(content, name, new Vector2(214f + col * width, -(row * rowHeight + 18f)), new Vector2(204f, 76f));
                var button = node.gameObject.AddComponent<Button>();
                string cost = route.stageCost != null && col < route.stageCost.Count ? route.stageCost[col].ToString() : "—";
                Action bindStage = null;
                if (TryGetComponent<AdvantureEvolutionMenu>(out var authored)
                    && Enum.TryParse<MixData.PlantType>(key, true, out var root)
                    && Enum.TryParse<MixData.PlantType>(stage.plantType, true, out var type))
                    bindStage = () => authored.BindStage(root, type, stage);
                Bind(button, $"{name}\n\n{route.routeName}\n阶段 {col + 1}\n消耗 {cost}\n伤害 {stage.attackDamage}\n生命 {stage.maxHealth}\n攻击间隔 {stage.attackInterval:0.##}", name, bindStage);
                var btnLabel = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (btnLabel != null)
                {
                    btnLabel.enableWordWrapping = false;
                    btnLabel.enableAutoSizing = true;
                    btnLabel.fontSizeMax = 24f;
                    btnLabel.fontSizeMin = 14f;
                }
            }
        }
    }

    private void Bind(Button button, string detail, string caption = null, Action bindStage = null)
    {
        nodes.Add(button);
        Action select = () =>
        {
            if (!ZoomView.CanSelect) return;
            if (selected != null) selected.color = selectedOriginal;
            selected = button.targetGraphic;
            if (selected != null)
            {
                selectedOriginal = selected.color;
                selected.color = Color.Lerp(selected.color, Highlight, 0.7f);
            }
            DetailText.text = detail;
            bindStage?.Invoke();
        };
        if (caption == null) button.onClick.AddListener(() => select());
        else EvolutionCardPanel.StyleButton(button, caption, select);
    }

    private static string PlantLabel(string key)
    {
        if (!string.IsNullOrEmpty(key) && Enum.TryParse<MixData.PlantType>(key, true, out var type)
            && AlmanacMgr.TryGetLatestPlantInfo((int)type, out var info) && !string.IsNullOrEmpty(info.name))
            return info.name;
        return string.IsNullOrEmpty(key) ? "未命名阶段" : key;
    }

    private static RectTransform At(Transform parent, string label, Vector2 position, Vector2 size)
    {
        var rect = EvolutionCardPanel.MakeRect(label, parent);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void FitSafeArea()
    {
        if (safe == null) return;
        var inherited = GetComponentInParent<UISafeAreaAdapter>();
        if (inherited != null && inherited.isActiveAndEnabled)
            Stretch(safe, Vector2.zero, Vector2.one);
        else
            IOSDisplayAdapter.ApplySafeArea(safe);
    }

    private void OnDestroy()
    {
        IOSDisplayAdapter.SafeAreaChanged -= FitSafeArea;
        if (current == this) current = null;
    }
}
