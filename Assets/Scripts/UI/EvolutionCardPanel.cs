using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class EvolutionCardPanel : MonoBehaviour
{
	private static readonly Color Surface = new Color32(49, 58, 42, 255);
	private static readonly Color Parchment = new Color32(248, 233, 199, 255);
	private static readonly Color Ink = new Color32(38, 41, 30, 255);
	private static readonly Color Active = new Color32(180, 218, 139, 255);
	private static readonly Color PlaqueInk = new Color32(28, 32, 68, 255);
	private static readonly Color ActivePlaque = new Color32(255, 224, 144, 255);
	private static Sprite buttonPlaque;
	private static EvolutionCardPanel current;
	private static int closeFrame = -1;

	private Transform owner;
	private bool closing;
	private Camera legacyCamera;
	private int previousEventMask;
	private RectTransform safeArea, frame, viewport, content, visibleRows, detailPage;
	private GridLayoutGroup grid;
	private ScrollRect scroll;
	private TextMeshProUGUI emptyText;
	private Button[] filterButtons;
	private Func<int, List<int>> idsForFilter;
	private Func<int, string> label;
	private Func<int, Sprite> portraitFor;
	private Func<int, string> searchAliases;
	private TMP_InputField searchField;
	private string query = string.Empty;
	private int selectedFilter;
	private Action<int> onSelect;
	private List<int> ids;
	private readonly List<EvolutionCardTile> tiles = new List<EvolutionCardTile>();
	private Vector2 previousSize;
	private int firstRow = -1;

	private const int PoolLimit = 48;
	private const float RowHeight = 92f;
	private const float Gap = 12f;
	public int ResultCount => ids?.Count ?? 0;
	public int AllocatedTileCount => tiles.Count;
	public static bool IsOpen => current != null && current.isActiveAndEnabled;
	public static bool BlocksLegacyPointer => IsOpen || closeFrame == Time.frameCount
		|| EvolutionModePanel.BlocksLegacyPointer
		|| EvolutionEntryButton.ContainsScreenPoint(Input.mousePosition);

	public static EvolutionCardPanel Open(Transform parent, string title, string[] filters,
		Func<int, List<int>> idsForFilter, Func<int, string> label, Action<int> select,
		Func<int, Sprite> portraitFor = null, string emptyMessage = "暂无符合条件的植物",
		Func<int, string> searchAliases = null)
	{
		EvolutionModePanel.CloseCurrent();
		if (IsOpen) current.Close();
		var root = new GameObject("EvolutionCardPanel", typeof(RectTransform), typeof(Canvas),
			typeof(CanvasScaler), typeof(GraphicRaycaster));
		var canvas = root.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 31000;
		var scaler = root.GetComponent<CanvasScaler>();
		IOSDisplayAdapter.ConfigureOverlayCanvas(scaler);
		var panel = root.AddComponent<EvolutionCardPanel>();
		panel.owner = parent;
		panel.idsForFilter = idsForFilter;
		panel.label = label;
		panel.onSelect = select;
		panel.portraitFor = portraitFor ?? PlantPortrait;
		panel.searchAliases = searchAliases;
		current = panel;
		panel.legacyCamera = Camera.main;
		if (panel.legacyCamera != null)
		{
			panel.previousEventMask = panel.legacyCamera.eventMask;
			panel.legacyCamera.eventMask = 0;
		}
		try
		{
			panel.Build(title, filters, emptyMessage);
			return panel;
		}
		catch
		{
			panel.Close();
			throw;
		}
	}

	public static Button CreateToggle(Transform parent, string text, Vector2 anchoredPosition, Action click)
	{
		var rect = MakeRect(text, parent);
		rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
		rect.sizeDelta = new Vector2(216f, 56f);
		rect.anchoredPosition = anchoredPosition;
		var button = rect.gameObject.AddComponent<EvolutionEntryButton>();
		StyleButton(button, text, click);
		button.FitCorner();
		return button;
	}

	private static Sprite PlantPortrait(int id)
	{
		GameObject preview = GameAPP.prePlantPrefab[id];
		return preview != null && preview.TryGetComponent<SpriteRenderer>(out var renderer) ? renderer.sprite : null;
	}

	private void Build(string title, string[] filters, string emptyMessage)
	{
		RectTransform shade = MakeRect("Backdrop", transform);
		Stretch(shade);
		var shadeImage = shade.gameObject.AddComponent<Image>();
		shadeImage.color = new Color(0, 0, 0, 0.72f);
		var dismiss = shade.gameObject.AddComponent<Button>();
		dismiss.targetGraphic = shadeImage;
		dismiss.transition = Selectable.Transition.None;
		dismiss.onClick.AddListener(() =>
		{
			if (detailPage != null) BackToIndex();
			else Close();
		});
		safeArea = MakeRect("SafeArea", transform);
		Stretch(safeArea);
		FitSafeArea();
		IOSDisplayAdapter.SafeAreaChanged += FitSafeArea;
		frame = MakeRect(title, safeArea);
		Stretch(frame, new Vector2(.055f, .07f), new Vector2(.945f, .93f));
		frame.gameObject.AddComponent<Image>().color = Surface;

		var header = MakeRect("Title", frame);
		Place(header, new Vector2(0,1), Vector2.one, new Vector2(32,-76), new Vector2(-178,-8));
		MakeText(header, title, 40, Color.white, TextAlignmentOptions.MidlineLeft);
		var close = MakeRect("Close", frame);
		Place(close, Vector2.one, Vector2.one, new Vector2(-156,-68), new Vector2(-24,-14));
		StyleButton(close.gameObject.AddComponent<Button>(), "关闭", Close);

		var tabs = MakeRect("Filters", frame);
		Place(tabs, new Vector2(0,1), Vector2.one, new Vector2(24,-140), new Vector2(-24,-82));
		var layout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
		layout.spacing = Gap;
		layout.childControlWidth = layout.childControlHeight = true;
		layout.childForceExpandWidth = layout.childForceExpandHeight = true;
		filterButtons = new Button[filters.Length];
		for (int i = 0; i < filters.Length; i++)
		{
			int index = i;
			var button = MakeRect(filters[i], tabs).gameObject.AddComponent<Button>();
			StyleButton(button, filters[i], () => SetFilter(index));
			filterButtons[i] = button;
		}

		if (searchAliases != null) BuildSearch();
		viewport = MakeRect("Viewport", frame);
		Place(viewport, Vector2.zero, Vector2.one, new Vector2(24,24), new Vector2(-24, searchField != null ? -222 : -156));
		viewport.gameObject.AddComponent<Image>().color = new Color32(32, 38, 31, 255);
		viewport.gameObject.AddComponent<RectMask2D>();
		scroll = viewport.gameObject.AddComponent<ScrollRect>();
		scroll.viewport = viewport;
		scroll.horizontal = false;
		scroll.movementType = ScrollRect.MovementType.Clamped;
		scroll.scrollSensitivity = 46f;
		content = MakeRect("Content", viewport);
		TopStretch(content);
		scroll.content = content;
		visibleRows = MakeRect("Visible rows", content);
		TopStretch(visibleRows);
		grid = visibleRows.gameObject.AddComponent<GridLayoutGroup>();
		grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
		grid.spacing = new Vector2(Gap, Gap);
		var empty = MakeRect("Empty", viewport);
		Stretch(empty);
		emptyText = MakeText(empty, emptyMessage, 27, Color.white, TextAlignmentOptions.Center);
		scroll.onValueChanged.AddListener(_ => UpdateGrid(false));
		Canvas.ForceUpdateCanvases();
		FitSafeArea();
		SetFilter(0);
	}

	private void BuildSearch()
	{
		var field = MakeRect("Search", frame);
		Place(field, new Vector2(0, 1), Vector2.one, new Vector2(24, -207), new Vector2(-24, -151));
		var fieldImage = field.gameObject.AddComponent<Image>();
		fieldImage.color = Parchment;
		searchField = field.gameObject.AddComponent<TMP_InputField>();
		searchField.targetGraphic = fieldImage;
		searchField.lineType = TMP_InputField.LineType.SingleLine;
		searchField.characterLimit = 80;
		searchField.richText = false;

		var clip = MakeRect("Text Area", field);
		Place(clip, Vector2.zero, Vector2.one, new Vector2(16, 5), new Vector2(-16, -5));
		clip.gameObject.AddComponent<RectMask2D>();
		searchField.textViewport = clip;
		var value = MakeRect("Text", clip);
		Stretch(value);
		var text = MakeText(value, "", 27, Ink, TextAlignmentOptions.MidlineLeft);
		text.richText = false;
		text.enableWordWrapping = false;
		text.enableAutoSizing = false;
		searchField.textComponent = text;
		var prompt = MakeRect("Placeholder", clip);
		Stretch(prompt);
		searchField.placeholder = MakeText(prompt, "搜索名称或编号", 27,
			new Color32(106, 107, 93, 255), TextAlignmentOptions.MidlineLeft);
		searchField.onValueChanged.AddListener(SetSearch);
	}

	public void SetSearch(string text)
	{
		if (searchField == null) return;
		string next = (text ?? string.Empty).Trim();
		if (next == query) return;
		query = next;
		if (searchField.text != text) searchField.SetTextWithoutNotify(text ?? string.Empty);
		RefreshResults();
	}

	private void SetFilter(int index)
	{
		selectedFilter = index;
		for (int i = 0; i < filterButtons.Length; i++)
		{
			var graphic = filterButtons[i].targetGraphic;
			bool usesPlaque = graphic is Image image && image.sprite != null;
			graphic.color = usesPlaque
				? (i == index ? ActivePlaque : Color.white)
				: (i == index ? Active : Parchment);
		}
		RefreshResults();
	}

	private void RefreshResults()
	{
		List<int> candidates = idsForFilter(selectedFilter) ?? new List<int>();
		if (query.Length == 0)
		{
			ids = candidates;
		}
		else
		{
			ids = new List<int>(candidates.Count);
			foreach (int id in candidates)
				if (ContainsQuery(label(id)) || ContainsQuery(searchAliases(id)))
					ids.Add(id);
		}
		emptyText.gameObject.SetActive(ids.Count == 0);
		scroll.StopMovement();
		content.anchoredPosition = Vector2.zero;
		UpdateGrid(true);
	}

	private bool ContainsQuery(string value) => !string.IsNullOrEmpty(value)
		&& value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

	private void FitSafeArea() => IOSDisplayAdapter.ApplySafeArea(safeArea);

	private void LateUpdate()
	{
		if (owner == null || !owner.gameObject.activeInHierarchy)
		{
			Close();
			return;
		}
		if (frame.gameObject.activeSelf && viewport.rect.size != previousSize) UpdateGrid(true);
	}

	// Only visible rows and two overscan rows have real card objects.
	private void UpdateGrid(bool force)
	{
		if (ids == null) return;
		var size = viewport.rect.size;
		if (size.x <= 0 || size.y <= 0) return;
		int columns = Mathf.Clamp(Mathf.FloorToInt((size.x + Gap) / (240f + Gap)), 1, 8);
		int rows = Mathf.CeilToInt((float)ids.Count / columns);
		int rowBudget = PoolLimit / columns;
		float pitch = Mathf.Max(RowHeight + Gap, Mathf.Ceil(size.y / (rowBudget - 2)));
		int poolRows = Mathf.Min(rowBudget, Mathf.CeilToInt(size.y / pitch) + 2);
		int first = Mathf.Clamp(Mathf.FloorToInt(content.anchoredPosition.y / pitch) - 1,
			0, Mathf.Max(0, rows - poolRows));
		if (!force && first == firstRow && size == previousSize) return;
		previousSize = size;
		firstRow = first;
		content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(0, rows * pitch - Gap));
		grid.constraintCount = columns;
		grid.cellSize = new Vector2((size.x - Gap * (columns-1)) / columns, pitch - Gap);
		visibleRows.anchoredPosition = new Vector2(0, -first * pitch);
		visibleRows.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Min(rows, poolRows) * pitch);
		int start = first * columns;
		int count = Mathf.Min(ids.Count - start, poolRows * columns);
		for (int i = tiles.Count; i < count; i++) tiles.Add(CreateTile());
		for (int i = 0; i < tiles.Count; i++)
		{
			tiles[i].gameObject.SetActive(i < count);
			if (i < count)
			{
				int id = ids[start + i];
				tiles[i].Bind(id, label(id), portraitFor(id));
			}
		}
	}

	private EvolutionCardTile CreateTile()
	{
		var card = MakeRect("Card", visibleRows);
		card.gameObject.AddComponent<Image>().color = Parchment;
		var portrait = MakeRect("Portrait", card);
		Stretch(portrait, new Vector2(.03f,.07f), new Vector2(.32f,.93f));
		var image = portrait.gameObject.AddComponent<Image>();
		image.preserveAspect = true;
		image.raycastTarget = false;
		var caption = MakeRect("Caption", card);
		Stretch(caption, new Vector2(.34f,.04f), new Vector2(.97f,.96f));
		var tile = card.gameObject.AddComponent<EvolutionCardTile>();
		tile.Initialize(scroll, onSelect, MakeText(caption, "", 27, Ink, TextAlignmentOptions.MidlineLeft), image);
		return tile;
	}

	internal static void StyleButton(Button button, string caption, Action click)
	{
		var bg = button.gameObject.AddComponent<Image>();
		bg.color = Parchment;
		if (buttonPlaque == null)
			buttonPlaque = Resources.Load<Sprite>("ui/spirte/gamemenu/SeedChooser_Button2");
		if (buttonPlaque != null)
		{
			bg.sprite = buttonPlaque;
			bg.type = Image.Type.Sliced;
			bg.color = Color.white;
		}
		button.targetGraphic = bg;
		button.onClick.AddListener(() => click());
		var labelRect = MakeRect("Label", button.transform);
		Place(labelRect, Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f));
		var label = MakeText(labelRect, caption, 24f, buttonPlaque != null ? PlaqueInk : Ink, TextAlignmentOptions.Center);
		label.fontStyle = FontStyles.Bold;
		label.enableWordWrapping = false;
		label.fontSizeMin = 16f;
	}

	internal static TextMeshProUGUI MakeText(RectTransform parent, string value, float size, Color color, TextAlignmentOptions alignment)
	{
		var text = parent.gameObject.AddComponent<TextMeshProUGUI>();
		var font = TMP_Settings.defaultFontAsset;
		if (font == null && TMP_Settings.fallbackFontAssets != null)
			font = TMP_Settings.fallbackFontAssets.Find(candidate => candidate != null && candidate.material != null);
		if (font != null) text.font = font;
		text.fontSize = size;
		text.enableAutoSizing = true;
		text.fontSizeMin = 18;
		text.fontSizeMax = size;
		text.color = color;
		text.alignment = alignment;
		text.text = value;
		text.raycastTarget = false;
		return text;
	}

	internal static RectTransform MakeRect(string name, Transform parent)
	{
		var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
		rect.SetParent(parent, false);
		return rect;
	}

	private static void Stretch(RectTransform rect) => Stretch(rect, Vector2.zero, Vector2.one);
	private static void Stretch(RectTransform rect, Vector2 min, Vector2 max) => Place(rect, min, max, Vector2.zero, Vector2.zero);
	private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 low, Vector2 high)
	{
		rect.anchorMin = min;
		rect.anchorMax = max;
		rect.offsetMin = low;
		rect.offsetMax = high;
	}

	private static void TopStretch(RectTransform rect)
	{
		rect.anchorMin = new Vector2(0,1);
		rect.anchorMax = new Vector2(1,1);
		rect.pivot = new Vector2(.5f,1);
		rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
	}

	// Keep the index alive so Back restores its tab, scroll position and recycled tiles.
	public void ShowDetail(string title, string description, Sprite portrait)
	{
		if (detailPage != null) return;
		frame.gameObject.SetActive(false);
		detailPage = MakeRect("Detail", safeArea);
		Stretch(detailPage, frame.anchorMin, frame.anchorMax);
		detailPage.gameObject.AddComponent<Image>().color = Surface;

		var heading = MakeRect("Title", detailPage);
		Place(heading, new Vector2(0, 1), Vector2.one, new Vector2(30, -80), new Vector2(-355, -12));
		MakeText(heading, title, 38, Color.white, TextAlignmentOptions.MidlineLeft);
		var back = MakeRect("Back", detailPage);
		Place(back, Vector2.one, Vector2.one, new Vector2(-336, -68), new Vector2(-170, -14));
		StyleButton(back.gameObject.AddComponent<Button>(), "返回索引", BackToIndex);
		var close = MakeRect("Close", detailPage);
		Place(close, Vector2.one, Vector2.one, new Vector2(-156, -68), new Vector2(-24, -14));
		StyleButton(close.gameObject.AddComponent<Button>(), "关闭", Close);

		if (portrait != null)
		{
			var area = MakeRect("Portrait", detailPage);
			Place(area, Vector2.zero, new Vector2(.27f, 1), new Vector2(24, 32), new Vector2(-5, -96));
			var image = area.gameObject.AddComponent<Image>();
			image.sprite = portrait;
			image.preserveAspect = true;
			image.raycastTarget = false;
		}

		var view = MakeRect("Text viewport", detailPage);
		Place(view, new Vector2(portrait != null ? .27f : 0f, 0), Vector2.one, new Vector2(24, 24), new Vector2(-24, -88));
		view.gameObject.AddComponent<Image>().color = Parchment;
		view.gameObject.AddComponent<RectMask2D>();
		var reader = view.gameObject.AddComponent<ScrollRect>();
		reader.viewport = view;
		reader.horizontal = false;
		reader.movementType = ScrollRect.MovementType.Clamped;
		reader.scrollSensitivity = 46f;
		var body = MakeRect("Description", view);
		TopStretch(body);
		var text = MakeText(body, description, 30, Ink, TextAlignmentOptions.TopLeft);
		text.enableAutoSizing = false;
		text.fontSize = 30;
		text.margin = new Vector4(26, 20, 26, 20);
		body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		reader.content = body;
	}

	private void BackToIndex()
	{
		detailPage.gameObject.SetActive(false);
		if (Application.isPlaying) Destroy(detailPage.gameObject);
		else DestroyImmediate(detailPage.gameObject);
		detailPage = null;
		frame.gameObject.SetActive(true);
	}

	public void Close()
	{
		if (closing) return;
		closing = true;
		gameObject.SetActive(false);
		if (Application.isPlaying) Destroy(gameObject);
		else DestroyImmediate(gameObject);
	}

	private void OnDisable()
	{
		IOSDisplayAdapter.SafeAreaChanged -= FitSafeArea;
		if (current != this) return;
		current = null;
		closeFrame = Time.frameCount;
		if (legacyCamera != null) legacyCamera.eventMask = previousEventMask;
	}
}
