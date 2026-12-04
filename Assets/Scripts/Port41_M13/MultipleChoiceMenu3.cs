using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using PlantType = MixData.PlantType;

public class MultipleChoiceMenu3 : BaseMenu
{
    public class Command
    {
        public string text;
        public bool enabled;
        public Action click;
        public string slot;

        public Command(string text, Action click, bool enabled = true, string slot = null)
        {
            this.text = text;
            this.click = click;
            this.enabled = enabled;
            this.slot = slot;
        }
    }

    [Serializable]
    public class CommandSlot
    {
        public string name;
        public RectTransform rect;
        public bool horizontal;
        public float spacing;
    }

    public class Option
    {
        public string title;
        public string text;
        public PlantType plant = PlantType.Nothing;
        public ZombieType zombie = (ZombieType)(-1);
        internal object buff;
        public Sprite previewSprite;
        public string previewMark;
        public bool showPreview = true;
        public float previewScale = 1f;
        public Vector2 previewOffset;
        public Vector2 previewSize;
        public Action<RectTransform> buildExtras;
        public string category;
        public int quality;
        public Quality frameType;
        public bool enabled = true;
        public bool sold;
        public string soldText;
        public bool selected;
        public Action click;
        public string secondaryText;
        public bool secondaryEnabled;
        public Action secondaryClick;
    }

    [Header("卡框与按钮")]
    [SerializeField] private List<BaseWindow> windows = new List<BaseWindow>();
    [SerializeField] private TheButton buttonTemplate;
    [SerializeField] private RectTransform toolbar;
    [SerializeField] private List<CommandSlot> commandSlots = new List<CommandSlot>();
    [Header("标题与底部文字")]
    [SerializeField] private TextMeshProUGUI titleLabel;
    [SerializeField] private TextMeshProUGUI subtitleLabel;
    [SerializeField] private TextMeshProUGUI shopLabel;
    [SerializeField] private TextMeshProUGUI economyLabel;
    [SerializeField] private TextMeshProUGUI pointsLabel;
    [SerializeField] private TextMeshProUGUI pageLabel;
    [Header("布局与交互")]
    [Range(1, 5)] [SerializeField] private int pageSize;
    [Range(1, 6)] [SerializeField] private int buttonColumns;
    [SerializeField] private Vector2 buttonSize;
    [SerializeField] private Vector2 buttonSpacing;
    [SerializeField] private bool closeOnSelect;
    public Action actionOnExit;
    public Action actionOnBackEnter;

    private readonly List<Option> options = new List<Option>();
    private readonly List<Option> results = new List<Option>();
    private readonly List<Command> commands = new List<Command>();
    private readonly List<TheButton> buttons = new List<TheButton>();
    private readonly List<Button> optionButtons = new List<Button>();
    private readonly List<Image> previewImages = new List<Image>();
    private readonly List<TextMeshProUGUI> previewMarks = new List<TextMeshProUGUI>();
    private readonly List<RectTransform> optionExtras = new List<RectTransform>();
    private readonly List<Option> renderedOptions = new List<Option>();
    private readonly Dictionary<GameObject, bool> hudStates = new Dictionary<GameObject, bool>();
    private readonly HashSet<object> inputBlockers = new HashSet<object>();
    private readonly HashSet<object> previewBlockers = new HashSet<object>();
    private Command previousPage, nextPage, close;
    private int page;
    private bool exited, ownsPause;
    private float previousTimeScale;
    private Board pauseBoard;
    private int previousStatus, pausedStatus;
    private int inputReleasedFrame = -1;
    private string query = "", category = "";
    private int? rarity;

    public TheButton ButtonTemplate => buttonTemplate;
    public IReadOnlyList<Command> Commands => commands;
    public bool InputBlocked => inputBlockers.Count != 0 || inputReleasedFrame == Time.frameCount;
    internal bool AllowGenericClose { get; set; } = true;
    public int InputRevision { get; private set; }
    public int OptionCount => options.Count;
    public int FilteredOptionCount => results.Count;
    public IReadOnlyList<Option> Options => options;
    public int Page => page;
    public int PageCount => Mathf.Max(1, Mathf.CeilToInt(results.Count / (float)PageSize));
    public int PageSize => Mathf.Clamp(pageSize, 1, Mathf.Max(1, windows.Count));
    public string Title => titleLabel != null ? titleLabel.text : string.Empty;
    public IReadOnlyList<BaseWindow> Windows => windows;

    protected override void Awake()
    {
        base.Awake();
        if (transform.Find("TravelBackdrop") is RectTransform backdrop)
        {
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            backdrop.localScale = Vector3.one;
        }
        windows.RemoveAll(window => window == null);
        if (buttonTemplate != null) buttonTemplate.gameObject.SetActive(false);
        previousPage = new Command("上一页", () => TurnPage(-1));
        nextPage = new Command("下一页", () => TurnPage());
        close = new Command("关闭", PopMenu);
        for (int i = 0; i < windows.Count; ++i)
        {
            var window = windows[i];
            int slot = i;
            if (window.image != null) window.image.raycastTarget = true;
            if (window.clickEvent == null) window.clickEvent = new UnityEvent();
            window.clickEvent.AddListener(() => ClickVisibleOption(slot));
            var secondary = window.transform.Find("Button");
            Button button = null;
            if (secondary is RectTransform rect && secondary.TryGetComponent<Image>(out var graphic))
            {
                button = rect.gameObject.GetComponent<Button>();
                if (button == null)
                {
                    button = rect.gameObject.AddComponent<Button>();
                }
                button.targetGraphic = graphic;
                graphic.raycastTarget = true;
                button.onClick.AddListener(() => ClickSecondary(slot));
                secondary.gameObject.SetActive(false);
            }
            var previewParent = window.axis != null ? window.axis : window.transform;
            var preview = EvolutionCardPanel.MakeRect("Preview", previewParent);
            previewImages.Add(preview.gameObject.AddComponent<Image>());
            previewImages[i].raycastTarget = false;
            previewImages[i].preserveAspect = true;
            var mark = EvolutionCardPanel.MakeRect("Preview mark", previewParent);
            mark.sizeDelta = new Vector2(140, 68);
            previewMarks.Add(EvolutionCardPanel.MakeText(mark, "", 28, Color.white, TextAlignmentOptions.Center));
            optionButtons.Add(button);
            optionExtras.Add(null);
            renderedOptions.Add(null);
        }
        Refresh();
    }

    internal void ApplyTravelShopLayout()
    {
        if (transform is RectTransform menuRect)
            InGameHudControls.Stretch(menuRect);
        // The live shop already lays out all five choices relative to the usable viewport.
        // Measuring the grid before Unity's layout rebuild shifts the entire menu.
        UISafeAreaAdapter.Attach(gameObject).UseViewportAnchorsOnly();
        if (transform.Find("Choice") is RectTransform row && row.TryGetComponent<GridLayoutGroup>(out var layout))
        {
            row.anchorMin = new Vector2(0f, 0.5f);
            row.anchorMax = new Vector2(1f, 0.5f);
            row.pivot = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = new Vector2(0f, -30f);
            row.sizeDelta = new Vector2(-96f, row.sizeDelta.y);
            layout.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            layout.constraintCount = 1;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = new Vector2(232f, 0f);
        }
        SetTravelHeading(titleLabel, 30f, 100f, 56f);
        SetTravelHeading(subtitleLabel, 111f, 162f, 32f);
    }

    private static void SetTravelHeading(TMP_Text label, float top, float bottom, float fontSize)
    {
        if (label == null) return;
        var rect = label.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.localScale = Vector3.one;
        rect.offsetMin = new Vector2(74f, -bottom);
        rect.offsetMax = new Vector2(-74f, -top);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f;
        label.fontSizeMax = fontSize;
    }

    public void ClearCommands() => SetCommands(null);
    public void ClearOptions() => SetOptions(null);
    public void ClickCommand(int index)
    {
        if ((uint)index < (uint)commands.Count) Invoke(commands[index]);
    }

    private void Invoke(Command command)
    {
        if (CanInteract && command.enabled) command.click?.Invoke();
    }

    private bool CanInteract => isActiveAndEnabled && Interactable && !InputBlocked && UIModalInput.CanReceive(this);

    public void ClickOption(int index)
    {
        if ((uint)index < (uint)options.Count) Invoke(options[index]);
    }

    private void Invoke(Option option)
    {
        if (!CanInteract || !option.enabled || option.sold) return;
        option.click?.Invoke();
        if (closeOnSelect && this != null && isActiveAndEnabled) PopMenu();
    }

    private Option AtSlot(int index)
    {
        if ((uint)index >= (uint)PageSize) return null;
        int position = page * PageSize + index;
        return position < results.Count ? results[position] : null;
    }

    private void ClickVisibleOption(int slot)
    {
        Option option = AtSlot(slot);
        if (option != null) Invoke(option);
    }

    private void ClickSecondary(int slot)
    {
        Option option = AtSlot(slot);
        if (CanInteract && option != null && option.secondaryEnabled) option.secondaryClick?.Invoke();
    }

    public static Quality Frame(int quality) => (Quality)Mathf.Clamp(quality, 0, (int)Quality.supremeRed);

    public void HideObjects(IEnumerable<GameObject> objects)
    {
        if (objects == null) return;
        foreach (var entry in objects)
        {
            if (entry == null || hudStates.ContainsKey(entry)) continue;
            hudStates.Add(entry, entry.activeSelf);
            entry.SetActive(false);
        }
    }

    public override void OnBackEnter()
    {
        actionOnBackEnter?.Invoke();
        Refresh();
    }

    public override void OnExit()
    {
        if (exited) return;
        exited = true;
        SetPaused(false);
        RestoreHiddenObjects();
        actionOnExit?.Invoke();
    }

    private void OnEnable() => exited = false;

    protected override void OnDestroy()
    {
        SetPaused(false);
        RestoreHiddenObjects();
        base.OnDestroy();
    }

    public void SetFilter(string search, string selectedCategory = null, int? quality = null)
    {
        query = (search ?? "").Trim();
        category = selectedCategory ?? "";
        rarity = quality;
        Refresh(true);
    }

    public void Refresh(bool resetPage = false)
    {
        results.Clear();
        foreach (Option option in options)
            if ((category.Length == 0 || string.Equals(option.category, category, StringComparison.OrdinalIgnoreCase))
                && (!rarity.HasValue || option.quality == rarity)
                && ModeItemFilter.Matches(query, option.title, option.text, ((int)option.plant).ToString(),
                    ((int)option.zombie).ToString()))
                results.Add(option);
        SetPage(resetPage ? 0 : page);
    }

    public TheButton RegisterButton(string name, UnityAction<MultipleChoiceMenu3, TheButton> onClick,
        bool interactable = true, bool left = false)
    {
        var command = new Command(name, null, interactable, left ? "ShopActions" : null);
        commands.Add(command);
        RenderButtons();
        command.click = () =>
        {
            int index = commands.IndexOf(command);
            if ((uint)index < (uint)buttons.Count) onClick?.Invoke(this, buttons[index]);
        };
        return buttons.Count >= commands.Count ? buttons[commands.Count - 1] : null;
    }

    public Option RegisterOption(string title, string text, UnityAction call, PlantType plantType = PlantType.Nothing,
        ZombieType zombieType = (ZombieType)(-1), Quality frameType = 0, bool interactable = true,
        Sprite previewSprite = null)
    {
        var option = new Option
        {
            title = title, text = text, click = () => call?.Invoke(), plant = plantType, zombie = zombieType,
            frameType = frameType, quality = (int)frameType, enabled = interactable, previewSprite = previewSprite
        };
        options.Add(option);
        Refresh();
        return option;
    }

    public void RegisterOptions(IEnumerable<Option> newOptions)
    {
        if (newOptions != null) options.AddRange(newOptions.Where(option => option != null));
        Refresh();
    }

    public void RegisterWindow(int count)
    {
        pageSize = Mathf.Clamp(count, 1, Mathf.Max(1, windows.Count));
        Refresh(true);
    }

    private void Render()
    {
        for (int i = 0; i < windows.Count; ++i)
        {
            var window = windows[i];
            Option option = AtSlot(i);
            window.gameObject.SetActive(option != null);
            if (option == null)
            {
                previewImages[i].sprite = null;
                previewImages[i].enabled = false;
                previewMarks[i].enabled = false;
                BindExtras(i, null);
                continue;
            }
            if (window.title != null) window.title.text = option.title ?? "";
            if (window.introduce != null)
                window.introduce.text = option.sold ? option.soldText ?? "已售出" : option.text ?? "";
            if (window.frameImage != null) window.frameImage.color = OptionColor(option);
            if (window.selectedLight != null) window.selectedLight.SetActive(option.selected);
            window.Interactable = option.enabled && !option.sold && !InputBlocked;
            if (optionButtons[i] != null)
            {
                var button = optionButtons[i];
                button.gameObject.SetActive(!string.IsNullOrEmpty(option.secondaryText));
                button.interactable = option.secondaryEnabled && !InputBlocked;
                var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) label.text = option.secondaryText;
            }
            RenderPreview(i, option);
            BindExtras(i, option);
        }
        SetLabel(pageLabel, PageCount > 1 ? $"{Page + 1} / {PageCount}" : "");
        RenderButtons();
    }

    private static Color OptionColor(Option option)
    {
        if (option.sold) return new Color32(157, 157, 157, 255);
        if (option.selected) return new Color32(181, 233, 140, 255);
        Quality frame = option.frameType == Quality.Default ? Frame(option.quality) : option.frameType;
        switch (frame)
        {
            case Quality.silver: return new Color32(193, 213, 226, 255);
            case Quality.gold: return new Color32(255, 220, 134, 255);
            case Quality.diamond: return new Color32(154, 228, 246, 255);
            case Quality.curse: return new Color32(206, 165, 237, 255);
            case Quality.iridescent: return new Color32(242, 177, 230, 255);
            case Quality.random: return new Color32(255, 186, 141, 255);
            case Quality.supremeRed: return new Color32(255, 149, 154, 255);
            default: return Color.white;
        }
    }

    private void RenderPreview(int index, Option option)
    {
        Image image = previewImages[index];
        Sprite sprite = option.previewSprite;
        if (option.showPreview && previewBlockers.Count == 0 && sprite == null)
        {
            if ((int)option.zombie >= 0)
                sprite = Round17MenuBindings.GetZombiePortrait((int)option.zombie)
                    ?? EvolutionZombieIndex.GetPortrait((int)option.zombie);
            else if ((int)option.plant >= 0)
                sprite = Round17MenuBindings.GetPlantPortrait((int)option.plant);
        }
        image.sprite = sprite;
        image.enabled = option.showPreview && previewBlockers.Count == 0 && sprite != null;
        var rect = image.rectTransform;
        rect.sizeDelta = option.previewSize == Vector2.zero ? new Vector2(150, 140) : option.previewSize;
        rect.anchoredPosition = option.previewOffset;
        rect.localScale = Vector3.one * Mathf.Max(.1f, option.previewScale);
        var mark = previewMarks[index];
        mark.enabled = option.showPreview && previewBlockers.Count == 0 && !string.IsNullOrEmpty(option.previewMark);
        mark.text = option.previewMark ?? "";
    }

    private void BindExtras(int index, Option option)
    {
        if (renderedOptions[index] == option) return;
        renderedOptions[index] = option;
        if (optionExtras[index] != null)
        {
            optionExtras[index].gameObject.SetActive(false);
            Destroy(optionExtras[index].gameObject);
            optionExtras[index] = null;
        }
        if (option?.buildExtras == null) return;
        var rect = EvolutionCardPanel.MakeRect("Option extras", windows[index].transform);
        rect.anchorMax = Vector2.one;
        rect.anchorMin = rect.offsetMin = rect.offsetMax = Vector2.zero;
        optionExtras[index] = rect;
        option.buildExtras(rect);
    }

    private void RenderButtons()
    {
        if (buttonTemplate == null || toolbar == null) return;
        previousPage.enabled = page > 0;
        nextPage.enabled = page + 1 < PageCount;
        bool showClose = AllowGenericClose && TravelRogueManager.Instance?.Menu != this;
        int paging = PageCount > 1 ? 2 : 0;
        int total = commands.Count + paging + (showClose ? 1 : 0);
        while (buttons.Count < total) buttons.Add(Instantiate(buttonTemplate, toolbar, false));
        var counts = new Dictionary<RectTransform, int>();
        for (int i = 0; i < buttons.Count; ++i)
        {
            var button = buttons[i];
            button.gameObject.SetActive(i < total);
            if (i >= total)
            {
                button.theEvent?.RemoveAllListeners();
                continue;
            }
            int auxiliaryIndex = i - commands.Count;
            Command command = i < commands.Count ? commands[i]
                : auxiliaryIndex == paging ? close : auxiliaryIndex == 0 ? previousPage : nextPage;
            CommandSlot slot = commandSlots.Find(entry => entry != null && entry.rect != null && entry.name == command.slot);
            RectTransform destination = slot?.rect ?? toolbar;
            counts.TryGetValue(destination, out int position);
            counts[destination] = position + 1;
            if (button.transform.parent != destination) button.transform.SetParent(destination, false);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = buttonSize;
            int columns = Mathf.Max(1, buttonColumns);
            rect.anchoredPosition = slot != null
                ? (slot.horizontal ? Vector2.right : Vector2.down) * (position * slot.spacing)
                : new Vector2((position % columns - (columns - 1) * .5f) * buttonSpacing.x,
                    -(position / columns) * buttonSpacing.y);
            button.Interactable = command.enabled && !InputBlocked;
            button.theEvent = new UnityEvent();
            button.theEvent.AddListener(() => Invoke(command));
            SetLabel(button.GetComponentInChildren<TextMeshProUGUI>(true), command.text);
            UISafeAreaAdapter.EnsureTouchTarget(button.HitGraphic);
        }
    }

    public void RestoreHiddenObjects()
    {
        foreach (var item in hudStates)
            if (item.Key != null) item.Key.SetActive(item.Value);
        hudStates.Clear();
    }

    public void SetCloseOnSelect(bool value) => closeOnSelect = value;

    public void SetCommandEnabled(int index, bool value)
    {
        if ((uint)index >= (uint)commands.Count) return;
        commands[index].enabled = value;
        RenderButtons();
    }

    public void SetCommands(IEnumerable<Command> newCommands)
    {
        var copy = newCommands?.Where(command => command != null).ToList();
        commands.Clear();
        if (copy != null) commands.AddRange(copy);
        RenderButtons();
    }

    public void SetContent(string title, string subtitle, List<Option> newOptions, List<Command> newCommands,
        bool resetPage = true)
    {
        var prep = transform.Find("Preparation");
        if (prep != null && (!TravelRogueManager.IsLevel || TravelRogueManager.Run == null))
            prep.gameObject.SetActive(false);
        SetTitle(title);
        SetDescription(subtitle);
        SetCommands(newCommands);
        SetOptions(newOptions, resetPage);
    }

    public void SetDescription(string text) => SetLabel(subtitleLabel, text);

    public void SetInputBlocked(object owner, bool blocked)
    {
        if (owner == null) return;
        bool changed = blocked ? inputBlockers.Add(owner) : inputBlockers.Remove(owner);
        if (!changed) return;
        InputRevision++;
        if (!blocked && inputBlockers.Count == 0) inputReleasedFrame = Time.frameCount;
        Render();
    }

    private void Update()
    {
        if (inputReleasedFrame >= 0 && inputReleasedFrame != Time.frameCount)
        {
            inputReleasedFrame = -1;
            Render();
        }
    }

    public void SetOptionEnabled(int index, bool value)
    {
        if ((uint)index >= (uint)options.Count) return;
        options[index].enabled = value;
        Render();
    }

    public void SetOptionSelected(int index, bool value)
    {
        if ((uint)index >= (uint)options.Count) return;
        options[index].selected = value;
        Render();
    }

    public void SetOptionSold(int index, bool value, string text = "已售出")
    {
        if ((uint)index >= (uint)options.Count) return;
        options[index].sold = value;
        options[index].soldText = text;
        Render();
    }

    public void SetOptions(IEnumerable<Option> newOptions, bool resetPage = true)
    {
        var copy = newOptions?.Where(option => option != null).ToList();
        options.Clear();
        if (copy != null) options.AddRange(copy);
        Refresh(resetPage);
    }

    public void SetPage(int value)
    {
        page = Mathf.Clamp(value, 0, PageCount - 1);
        Render();
    }

    public void SetPaused(bool paused, GameStatus status = GameStatus.Pause)
    {
        if (paused == ownsPause) return;
        if (paused)
        {
            pauseBoard = Board.Instance;
            previousTimeScale = Time.timeScale;
            previousStatus = GameAPP.theGameStatus;
            pausedStatus = (int)status;
            Time.timeScale = 0f;
            GameAPP.theGameStatus = pausedStatus;
        }
        else
        {
            if (ReferenceEquals(Board.Instance, pauseBoard))
            {
                if (Time.timeScale == 0f) Time.timeScale = previousTimeScale;
                if (GameAPP.theGameStatus == pausedStatus) GameAPP.theGameStatus = previousStatus;
            }
            pauseBoard = null;
        }
        ownsPause = paused;
    }

    public void SetPreviewsHidden(object owner, bool hidden)
    {
        if (owner == null) return;
        if (hidden ? previewBlockers.Add(owner) : previewBlockers.Remove(owner)) Render();
    }

    public void SetSummary(string left, string right, string center)
    {
        SetLabel(shopLabel, left);
        SetLabel(economyLabel, right);
        SetLabel(pointsLabel, center);
    }

    public void SetTitle(string title) => SetLabel(titleLabel, title);
    public void TurnPage(int offset = 1) => SetPage(page + offset);

    private static void SetLabel(TextMeshProUGUI label, string text)
    {
        if (label != null) label.text = text ?? "";
    }
}
