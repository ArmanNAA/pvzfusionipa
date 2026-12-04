using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A bounded window onto a filtered, paged inventory inside an authored mode menu.</summary>
[DisallowMultipleComponent]
public sealed class ModeInventoryPanel : MonoBehaviour
{
    public sealed class Entry
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public string Category { get; }
        public string Rarity { get; }
        public Action Select { get; }
        public Func<Sprite> Portrait { get; }

        public Entry(string id, string title, string description, string category, string rarity,
            Action select = null, Func<Sprite> portrait = null)
        {
            Portrait = portrait;
            Id = id ?? string.Empty;
            Title = title ?? Id;
            Description = description ?? string.Empty;
            Category = category ?? string.Empty;
            Rarity = rarity ?? string.Empty;
            Select = select;
        }
    }

    public const int PoolLimit = 48;
    public const int PageSize = 120;
    private const float Gap = 10f;

    private readonly List<Entry> entries = new List<Entry>();
    private readonly List<Entry> results = new List<Entry>();
    private readonly List<ModeInventoryTile> tiles = new List<ModeInventoryTile>();
    private List<string> categories = new List<string>();
    private List<string> rarities = new List<string>();
    private RectTransform viewport, content;
    private ScrollRect scroll;
    private TMP_InputField search;
    private TextMeshProUGUI categoryLabel, rarityLabel, status, empty;
    private Button previous, next;
    private Vector2 viewportSize;
    private int startIndex = -1;
    private string query = "", category = "", rarity = "";
    private Entry selected;
    private TravelRogueTooltip tooltip;
    public int ResultCount => results.Count;
    public int Page { get; private set; }
    public int PageCount => Mathf.Max(1, Mathf.CeilToInt(results.Count / (float)PageSize));
    public IReadOnlyList<ModeInventoryTile> Tiles => tiles;
    public ScrollRect Scroll => scroll;
    public Entry Selected => selected;
    public bool DetailsVisible => tooltip != null && tooltip.gameObject.activeSelf;

    public static ModeInventoryPanel Mount(Transform parent, Vector2 low, Vector2 high)
    {
        var host = EvolutionCardPanel.MakeRect("Inventory browser", parent);
        Place(host, low, high, Vector2.zero, Vector2.zero);
        var panel = host.gameObject.AddComponent<ModeInventoryPanel>();
        panel.Build(host);
        return panel;
    }

    private void Build(RectTransform host)
    {
        var controls = EvolutionCardPanel.MakeRect("Filters", host);
        Place(controls, new Vector2(0, 1), Vector2.one, new Vector2(0, -66), Vector2.zero);
        var field = EvolutionCardPanel.MakeRect("Search", controls);
        Place(field, Vector2.zero, new Vector2(.48f, 1), Vector2.zero, new Vector2(-5, 0));
        var background = field.gameObject.AddComponent<Image>();
        background.color = new Color32(249, 235, 198, 255);
        search = field.gameObject.AddComponent<TMP_InputField>();
        search.targetGraphic = background;
        var textArea = EvolutionCardPanel.MakeRect("Text Area", field);
        Place(textArea, Vector2.zero, Vector2.one, new Vector2(10, 4), new Vector2(-10, -4));
        textArea.gameObject.AddComponent<RectMask2D>();
        search.textViewport = textArea;
        search.textComponent = CreateText(textArea, "Text", "", Color.black, TextAlignmentOptions.MidlineLeft);
        search.placeholder = CreateText(textArea, "Placeholder", "搜索名称或编号", new Color32(100, 95, 82, 255),
            TextAlignmentOptions.MidlineLeft);
        search.onValueChanged.AddListener(SetSearch);

        AddButton(controls, new Vector2(.48f, 0), new Vector2(.74f, 1), "分类：全部", CycleCategory, out categoryLabel);
        AddButton(controls, new Vector2(.74f, 0), Vector2.one, "稀有度：全部", CycleRarity, out rarityLabel);
        categoryLabel.enableWordWrapping = rarityLabel.enableWordWrapping = false;
        var pager = EvolutionCardPanel.MakeRect("Pages", host);
        Place(pager, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 66));
        previous = AddButton(pager, Vector2.zero, new Vector2(.25f, 1), "上一页", () => MovePage(-1), out _);
        next = AddButton(pager, new Vector2(.75f, 0), Vector2.one, "下一页", () => MovePage(1), out _);
        var count = EvolutionCardPanel.MakeRect("Count", pager);
        Place(count, new Vector2(.25f, 0), new Vector2(.75f, 1), Vector2.zero, Vector2.zero);
        status = EvolutionCardPanel.MakeText(count, "", 32, Color.white, TextAlignmentOptions.Center);

        viewport = EvolutionCardPanel.MakeRect("Scroll View", host);
        Place(viewport, Vector2.zero, Vector2.one, new Vector2(0, 76), new Vector2(0, -76));
        viewport.gameObject.AddComponent<Image>().color = new Color32(30, 38, 31, 210);
        viewport.gameObject.AddComponent<RectMask2D>();
        var blank = viewport.gameObject.AddComponent<Button>();
        blank.targetGraphic = viewport.GetComponent<Image>();
        blank.transition = Selectable.Transition.None;
        blank.onClick.AddListener(ClearSelection);
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        content = EvolutionCardPanel.MakeRect("Content", viewport);
        Place(content, new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
        content.pivot = new Vector2(.5f, 1);
        scroll.content = content;
        scroll.onValueChanged.AddListener(_ => RefreshTiles());
        empty = CreateText(viewport, "Empty", "暂无符合条件的条目", Color.white, TextAlignmentOptions.Center);
        RefreshPage();
    }

    public void SetEntries(IEnumerable<Entry> source)
    {
        entries.Clear();
        if (source != null) entries.AddRange(source.Where(entry => entry != null));
        categories = entries.Select(entry => entry.Category).Where(value => value.Length != 0).Distinct().ToList();
        rarities = entries.Select(entry => entry.Rarity).Where(value => value.Length != 0).Distinct().ToList();
        if (!categories.Contains(category)) category = "";
        if (!rarities.Contains(rarity)) rarity = "";
        RefreshResults();
    }

    public void SetFilter(string selectedCategory, string selectedRarity)
    {
        category = selectedCategory ?? "";
        rarity = selectedRarity ?? "";
        RefreshResults();
    }

    public void SetSearch(string value)
    {
        query = (value ?? "").Trim();
        if (search.text != query) search.SetTextWithoutNotify(query);
        RefreshResults();
    }

    public void MovePage(int direction)
    {
        int nextPage = Mathf.Clamp(Page + direction, 0, PageCount - 1);
        if (nextPage == Page) return;
        Page = nextPage;
        RefreshPage();
    }

    public void ScrollTo(float normalizedPosition)
    {
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = Mathf.Clamp01(normalizedPosition);
        RefreshTiles();
    }

    public void HideDetails()
    {
        if (tooltip != null) tooltip.Hide();
    }

    private void CycleCategory() => SetFilter(NextValue(categories, category), rarity);
    private void CycleRarity() => SetFilter(category, NextValue(rarities, rarity));

    private static string NextValue(List<string> values, string current)
    {
        int offset = values.IndexOf(current) + 1;
        return offset < values.Count ? values[offset] : "";
    }

    private void RefreshResults()
    {
        results.Clear();
        foreach (Entry entry in entries)
            if ((category.Length == 0 || entry.Category == category)
                && (rarity.Length == 0 || entry.Rarity == rarity)
                && ModeItemFilter.Matches(query, entry.Id, entry.Title, entry.Description))
                results.Add(entry);
        categoryLabel.text = "分类：" + (category.Length == 0 ? "全部" : category);
        rarityLabel.text = "稀有度：" + (rarity.Length == 0 ? "全部" : rarity);
        Page = 0;
        RefreshPage();
    }

    private void RefreshPage()
    {
        ClearSelection();
        startIndex = -1;
        scroll.StopMovement();
        content.anchoredPosition = Vector2.zero;
        empty.gameObject.SetActive(results.Count == 0);
        status.text = $"{Page + 1} / {PageCount} · {results.Count}";
        previous.interactable = Page > 0;
        next.interactable = Page + 1 < PageCount;
        RefreshTiles();
    }

    private void OnEnable()
    {
        Canvas.willRenderCanvases += RefreshViewport;
    }

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= RefreshViewport;
        ClearSelection();
    }

    private void LateUpdate() => RefreshViewport();

    private void RefreshViewport()
    {
        if (viewport != null && viewportSize != viewport.rect.size) RefreshTiles();
    }

    private void RefreshTiles()
    {
        Vector2 size = viewport.rect.size;
        if (size.x <= 0f || size.y <= 0f) return;
        int columns = Mathf.Clamp(Mathf.FloorToInt((size.x + Gap) / 250f), 1, 8);
        int rowBudget = PoolLimit / columns;
        float pitch = Mathf.Max(84f + Gap, Mathf.Ceil(size.y / (rowBudget - 2)));
        int liveRows = Mathf.Min(rowBudget, Mathf.CeilToInt(size.y / pitch) + 2);
        int count = Mathf.Min(PageSize, results.Count - Page * PageSize);
        int rows = Mathf.CeilToInt(count / (float)columns);
        int first = Mathf.Clamp(Mathf.FloorToInt(content.anchoredPosition.y / pitch) - 1, 0,
            Mathf.Max(0, rows - liveRows));
        int start = first * columns;
        if (startIndex == start && viewportSize == size) return;

        startIndex = start;
        viewportSize = size;
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(size.y, rows * pitch - Gap));
        float width = (size.x - Gap * (columns - 1)) / columns;
        int visible = Mathf.Min(count - start, columns * liveRows);
        while (tiles.Count < visible) tiles.Add(CreateTile());
        for (int i = 0; i < tiles.Count; ++i)
        {
            var tile = tiles[i];
            tile.gameObject.SetActive(i < visible);
            if (i >= visible) continue;
            var rect = (RectTransform)tile.transform;
            rect.anchoredPosition = new Vector2(i % columns * (width + Gap), -(first + i / columns) * pitch);
            rect.sizeDelta = new Vector2(width, pitch - Gap);
            Entry entry = results[Page * PageSize + start + i];
            tile.Bind(entry, entry == selected);
            UISafeAreaAdapter.EnsureTouchTarget(tile.GetComponent<Image>());
        }
    }

    private ModeInventoryTile CreateTile()
    {
        var rect = EvolutionCardPanel.MakeRect("Entry", content);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        var image = rect.gameObject.AddComponent<Image>();
        var label = CreateText(rect, "Label", "", Color.black, TextAlignmentOptions.Center);
        var portraitRect = EvolutionCardPanel.MakeRect("Portrait", rect);
        Place(portraitRect, Vector2.zero, new Vector2(.27f, 1f), new Vector2(8f, 5f), new Vector2(-4f, -5f));
        var portrait = portraitRect.gameObject.AddComponent<Image>();
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;
        portrait.enabled = false;
        var tile = rect.gameObject.AddComponent<ModeInventoryTile>();
        tile.Initialize(this, label, image, portrait);
        return tile;
    }

    internal void SelectEntry(ModeInventoryTile tile, bool details)
    {
        if (tile.Entry == null || !UIModalInput.CanReceive(tile)) return;
        bool repeat = selected == tile.Entry;
        selected = tile.Entry;
        foreach (var other in tiles) other.SetSelected(other.Entry == selected);
        if (details || repeat)
        {
            if (tooltip == null) tooltip = TravelRogueTooltip.Create(transform);
            tooltip.Show(selected.Title, selected.Description, (RectTransform)tile.transform);
        }
        else selected.Select?.Invoke();
    }

    private void ClearSelection()
    {
        selected = null;
        foreach (var tile in tiles) tile.SetSelected(false);
        HideDetails();
    }

    private void OnDestroy()
    {
        if (tooltip != null) Destroy(tooltip.gameObject);
    }

    private static Button AddButton(Transform parent, Vector2 low, Vector2 high, string caption, Action action,
        out TextMeshProUGUI label)
    {
        var rect = EvolutionCardPanel.MakeRect(caption, parent);
        Place(rect, low, high, new Vector2(4, 0), new Vector2(-4, 0));
        var button = rect.gameObject.AddComponent<Button>();
        EvolutionCardPanel.StyleButton(button, caption, action);
        label = button.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null) FitCaption(label);
        return button;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string text, Color color,
        TextAlignmentOptions alignment)
    {
        var rect = EvolutionCardPanel.MakeRect(name, parent);
        Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var label = EvolutionCardPanel.MakeText(rect, text, 27, color, alignment);
        FitCaption(label);
        return label;
    }

    private static void FitCaption(TextMeshProUGUI label)
    {
        label.enableAutoSizing = true;
        label.fontSizeMax = label.fontSize;
        label.fontSizeMin = Mathf.Min(18f, label.fontSizeMax);
        label.enableWordWrapping = true;
    }

    private static void Place(RectTransform rect, Vector2 low, Vector2 high, Vector2 offsetLow, Vector2 offsetHigh)
    {
        rect.anchorMin = low;
        rect.anchorMax = high;
        rect.offsetMin = offsetLow;
        rect.offsetMax = offsetHigh;
    }
}
