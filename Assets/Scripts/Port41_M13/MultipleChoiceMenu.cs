using System;
using System.Collections.Generic;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.Events;
using PlantType = MixData.PlantType;

public class MultipleChoiceMenu : BaseMenu
{
    public class OptionData
    {
        public string title;
        public string text;
        public UnityAction call;
        public PlantType thePlantType;
        public ZombieType theZombieType;
        public Quality quality;
        public bool interactable;
        public Sprite previewSprite;

        public OptionData(string title, string text, UnityAction call, PlantType thePlantType,
            ZombieType theZombieType, Quality quality, bool interactable, Sprite previewSprite = null)
        {
            this.title = title;
            this.text = text;
            this.call = call;
            this.thePlantType = thePlantType;
            this.theZombieType = theZombieType;
            this.quality = quality;
            this.interactable = interactable;
            this.previewSprite = previewSprite;
        }
    }

    public BaseWindow sampleBaseWindow;
    public TheButton refreshButton;
    public TheButton cancelButton;
    public TheButton turnPageButton;
    public Action actionOnExit;
    public Action actionOnRefresh;
    public Dictionary<BaseWindow, OptionData> windowOptionPairs = new Dictionary<BaseWindow, OptionData>();
    public readonly List<OptionData> optionDatas = new List<OptionData>();
    public readonly List<OptionData> restOptionDatas = new List<OptionData>();
    [Header("确认模式")]
    public bool confirmMode;
    public TheButton confirmButton;
    public BaseWindow currentSelect;
    public bool KeySelect { get; set; }
    public int OptionCount => optionDatas.Count;

    private readonly List<BaseWindow> windows = new List<BaseWindow>();
    private readonly List<TheButton> extraButtons = new List<TheButton>();
    private int page;
    private int pageSize = 1;
    private int usesLeft;
    private bool ordered;
    private bool usePages = true;
    private bool centerWindows;

    protected override void Awake()
    {
        base.Awake();
        Bind(cancelButton, PopMenu);
        Bind(refreshButton, Refresh);
        Bind(turnPageButton, () =>
        {
            page = (page + 1) % PageCount;
            Render();
        });
        Bind(confirmButton, Confirm);
        RegisterWindow(1);
    }

    private int PageCount => Mathf.Max(1, Mathf.CeilToInt(optionDatas.Count / (float)pageSize));
    private static void Bind(TheButton button, UnityAction action)
    {
        if (button == null) return;
        if (button.theEvent == null) button.theEvent = new UnityEvent();
        button.theEvent.AddListener(action);
    }

    public override void OnExit()
    {
        if (GameAPP.board != null && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Pause)
        {
            Time.timeScale = GameSpeedMgr.Normalize(GameAPP.gameSpeed);
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        }
        actionOnExit?.Invoke();
    }

    public void ClearOptions()
    {
        optionDatas.Clear();
        restOptionDatas.Clear();
        page = 0;
        Render();
    }

    private void Confirm()
    {
        if (currentSelect != null && windowOptionPairs.TryGetValue(currentSelect, out var option) && option.interactable)
        {
            option.call?.Invoke();
            if (this != null && gameObject != null && gameObject.activeInHierarchy)
                PopMenu();
        }
    }

    private void Refresh()
    {
        if (usesLeft <= 0) return;
        usesLeft--;
        actionOnRefresh?.Invoke();
        if (!ordered && PageCount > 1) page = (page + 1) % PageCount;
        Render();
    }

    public TheButton RegisterButton(string name, UnityAction<MultipleChoiceMenu, TheButton> onClick,
        bool interactable, bool left = false)
    {
        if (cancelButton == null) return null;
        var button = Instantiate(cancelButton, cancelButton.transform.parent, false);
        button.theEvent = new UnityEvent();
        button.theEvent_up = new UnityEvent();
        button.theEvent.AddListener(() => onClick?.Invoke(this, button));
        button.gameObject.SetActive(true);
        button.Interactable = interactable;
        var rect = (RectTransform)button.transform;
        rect.anchoredPosition += (left ? Vector2.left : Vector2.right) * (rect.rect.width + 10f)
            * (extraButtons.Count + 1);
        var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.text = name;
        extraButtons.Add(button);
        return button;
    }

    public void RegisterOption(string title, string text, UnityAction call, PlantType plantType = PlantType.Nothing,
        ZombieType zombieType = (ZombieType)(-1), Quality frameType = 0, bool interactable = true,
        Sprite previewSprite = null)
    {
        optionDatas.Add(new OptionData(title, text, call, plantType, zombieType, frameType, interactable, previewSprite));
        Render();
    }

    public void RegisterOptions(List<MultipleChoiceOptionData> options)
    {
        if (options == null) return;
        foreach (var option in options)
            if (option != null)
                optionDatas.Add(new OptionData(option.title, option.text, option.call, option.plantType,
                    option.zombieType, Quality.Default, true));
        Render();
    }

    public void RegisterWindow(int count)
    {
        pageSize = Mathf.Clamp(count, 1, 5);
        if (sampleBaseWindow == null) return;
        while (windows.Count < pageSize)
        {
            int slot = windows.Count;
            var window = slot == 0 ? sampleBaseWindow
                : Instantiate(sampleBaseWindow, sampleBaseWindow.transform.parent, false);
            window.clickEvent = new UnityEvent();
            window.clickEvent.AddListener(() => SelectWindow(window));
            if (window.image != null) window.image.raycastTarget = true;
            windows.Add(window);
        }
        Render();
    }

    private void SelectWindow(BaseWindow window)
    {
        if (!windowOptionPairs.TryGetValue(window, out var option) || !option.interactable) return;
        foreach (var w in windows)
            if (w != null && w != window) w.OnDisSelect();
        currentSelect = window;
        if (confirmMode && confirmButton != null)
        {
            confirmButton.Interactable = true;
            if (window.selectedLight != null) window.selectedLight.SetActive(true);
        }
        else Confirm();
    }

    public void CenterWindows()
    {
        centerWindows = true;
        Render();
    }

    public void SetCancelable(bool cancelable, bool interactable = true)
    {
        if (cancelButton == null) return;
        cancelButton.gameObject.SetActive(cancelable);
        cancelButton.Interactable = interactable;
    }

    public void SetOrdered(bool value) => ordered = value;

    public void SetRefreshable(bool refreshable, int refreshCount = 0, bool refreshDistinct = false,
        bool interactable = true, bool enableTurnPage = false)
    {
        usesLeft = refreshable && interactable ? Mathf.Max(0, refreshCount) : 0;
        usePages = enableTurnPage;
        if (refreshButton != null) refreshButton.gameObject.SetActive(refreshable);
        Render();
    }

    private void Render()
    {
        windowOptionPairs.Clear();
        currentSelect = null;
        page = Mathf.Clamp(page, 0, PageCount - 1);
        for (int i = 0; i < windows.Count; i++)
        {
            var window = windows[i];
            int index = page * pageSize + i;
            window.gameObject.SetActive(i < pageSize && index < optionDatas.Count);
            if (!window.gameObject.activeSelf)
            {
                window.SetPreviewSprite(null);
                continue;
            }
            var option = optionDatas[index];
            windowOptionPairs.Add(window, option);
            window.Interactable = option.interactable;
            if (window.title != null) window.title.text = option.title;
            if (window.introduce != null) window.introduce.text = option.text;
            window.SetImage(option.quality);
            if (option.previewSprite != null)
                window.SetPreviewSprite(option.previewSprite);
            else if ((int)option.theZombieType >= 0)
                window.SetZombie(option.theZombieType);
            else if ((int)option.thePlantType >= 0)
                window.SetPlant(option.thePlantType);
            else
                window.SetPreviewSprite(null);
            if (window.selectedLight != null) window.selectedLight.SetActive(false);

            var rect = (RectTransform)window.transform;
            var sample = (RectTransform)sampleBaseWindow.transform;
            bool hasLayoutGroup = sample.parent != null && sample.parent.GetComponent<UnityEngine.UI.LayoutGroup>() != null;
            float step = sample.rect.width + 10f;
            if (centerWindows && !hasLayoutGroup && transform is RectTransform root)
            {
                float center = sample.parent.InverseTransformPoint(root.TransformPoint(root.rect.center)).x;
                float anchorOrigin = sample.localPosition.x - sample.anchoredPosition.x;
                int visible = Mathf.Min(pageSize, optionDatas.Count - page * pageSize);
                rect.anchoredPosition = new Vector2(center - anchorOrigin + (i - (visible - 1) * 0.5f) * step,
                    sample.anchoredPosition.y);
            }
            else if (!hasLayoutGroup && i > 0)
                rect.anchoredPosition = sample.anchoredPosition + Vector2.right * step * i;
        }
        if (sampleBaseWindow != null && sampleBaseWindow.transform.parent is RectTransform layoutParent
            && layoutParent.GetComponent<UnityEngine.UI.LayoutGroup>() != null)
            UnityEngine.UI.LayoutRebuilder.MarkLayoutForRebuild(layoutParent);
        if (turnPageButton != null) turnPageButton.gameObject.SetActive(usePages && PageCount > 1);
        if (refreshButton != null) refreshButton.Interactable = usesLeft > 0;
        if (confirmButton != null) confirmButton.Interactable = false;
    }
}
