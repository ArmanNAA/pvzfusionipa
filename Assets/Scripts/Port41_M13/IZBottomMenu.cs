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

public class IZBottomMenu : BaseMenu
{
    public static IZBottomMenu Instance;
    public GameObject zombieLibary;
    public GameObject plantLibrary;
    public GameObject switchModeButton;
    public GameObject eveModeButton;
    public GameObject newEveModeButton;
    public GameObject customModeButton;
    public GameObject lookBuffButton;
    public List<TextMeshProUGUI> levelName = new List<TextMeshProUGUI>();
    private readonly List<CanvasGroup> commandGroups = new List<CanvasGroup>();
    private int openEvePickers;

    protected override void Awake()
    {
        Instance = this;
        UISafeAreaAdapter.Attach(gameObject).UseViewportAnchorsOnly();
        LayoutEveControls();
        SetLevelName();
        NormalMode();
    }

    private void LayoutEveControls()
    {
        // The authored mode panels share a position. Keep the mode buttons
        // visible in their own row and move the active commands above them.
        if (!TryGetComponent<Canvas>(out var canvas))
            canvas = gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerName = "UI";
        canvas.sortingOrder = 20;
        if (!TryGetComponent<GraphicRaycaster>(out _)) gameObject.AddComponent<CameraCanvasRaycaster>();
        foreach (var path in new[] { "SlowTrigger", "BackToMenu", "MoneyBank/BeanCount", "MoneyBank/BeanCount_1" })
        {
            var legacy = transform.Find(path);
            if (legacy != null) legacy.gameObject.SetActive(false);
        }

        if (transform.Find("MoneyBank") is RectTransform moneyRect)
        {
            moneyRect.anchorMin = moneyRect.anchorMax = moneyRect.pivot = Vector2.zero;
            moneyRect.localScale = Vector3.one * 1.6f;
            moneyRect.anchoredPosition = new Vector2(28f, 18f);
        }
        if (transform.Find("LevelName") is RectTransform levelRect)
        {
            levelRect.anchorMin = levelRect.anchorMax = Vector2.zero;
            levelRect.pivot = new Vector2(0f, 0.5f);
            levelRect.localScale = Vector3.one;
            levelRect.sizeDelta = new Vector2(480f, 44f);
            levelRect.anchoredPosition = new Vector2(300f, 44f);
            foreach (var label in levelRect.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label == null) continue;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.enableWordWrapping = false;
                label.enableAutoSizing = true;
                label.fontSizeMin = 18f;
                label.fontSizeMax = 30f;
            }
        }

        LayoutButtons("Options", 20f);
        LayoutButtons("EveOptions", 91f);
        LayoutButtons("NewEveOptions", 91f, teamGrid: true);
        HideBehindBuffPicker("CustomOptions");
        HideBehindBuffPicker("LookBuffs");
    }

    private void LayoutButtons(string name, float bottom, bool teamGrid = false)
    {
        var panel = transform.Find(name) as RectTransform;
        if (panel == null) return;
        // Both legacy grids were authored to drive children to the same
        // upper-left layout. The live viewport layout owns their anchors.
        foreach (var group in panel.GetComponents<LayoutGroup>()) group.enabled = false;
        foreach (var fitter in panel.GetComponents<ContentSizeFitter>()) fitter.enabled = false;
        InGameHudControls.Stretch(panel);
        HideBehindBuffPicker(name);
        const int columns = 4;
        var controls = panel.GetComponentsInChildren<UIButton>(true);
        for (int i = 0; i < controls.Length; i++)
        {
            var button = controls[i];
            if (!(button.transform is RectTransform rect)) continue;
            rect.SetParent(panel, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(156f, 54f);
            int column = i % columns;
            int row = i / columns;
            if (teamGrid && button.name.Length == 5 && button.name.StartsWith("Team", StringComparison.Ordinal)
                && int.TryParse(button.name.Substring(4), out int team) && team >= 1 && team <= 5)
            {
                column = 5 - team;
                row = 0;
            }
            else if (teamGrid)
            {
                column = button.name == "SelectTeam" ? 4 : 0;
                row = 1;
                rect.sizeDelta = new Vector2(194f, 54f);
            }
            rect.anchoredPosition = new Vector2(-24f - column * 168f, bottom + row * 62f);
            var hit = button.HitGraphic;
            var caption = rect.Find("text2")?.GetComponent<TMP_Text>();
            foreach (var graphic in rect.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic == hit;
            foreach (var label in rect.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.transform == rect) continue;
                if (caption != null && label != caption && label.text == caption.text)
                {
                    label.gameObject.SetActive(false);
                    continue;
                }
                var labelRect = label.rectTransform;
                InGameHudControls.Stretch(labelRect);
                labelRect.offsetMin = new Vector2(8f, 4f);
                labelRect.offsetMax = new Vector2(-8f, -4f);
                label.margin = Vector4.zero;
                label.enableWordWrapping = false;
                label.enableAutoSizing = true;
                label.fontSizeMin = 13f;
                label.fontSizeMax = label.text.Contains("\n") ? 17f : 22f;
                label.lineSpacing = 0f;
                label.alignment = TextAlignmentOptions.Center;
                label.color = new Color32(255, 234, 175, 255);
            }
            if (hit != null) UISafeAreaAdapter.EnsureTouchTarget(hit);
        }
    }

    private void HideBehindBuffPicker(string name)
    {
        var panel = transform.Find(name);
        if (panel == null) return;
        if (!panel.TryGetComponent<CanvasGroup>(out var group))
            group = panel.gameObject.AddComponent<CanvasGroup>();
        commandGroups.Add(group);
    }

    internal void SetBuffPickerOpen(bool open)
    {
        openEvePickers = Mathf.Max(0, openEvePickers + (open ? 1 : -1));
        bool visible = openEvePickers == 0;
        foreach (var group in commandGroups)
        {
            if (group == null) continue;
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            group.interactable = visible;
        }
    }

    public void Balance()
    {
        var board = Board.Instance;
        if (board == null) return;
        board.evebalance = !board.evebalance;
        InGameText.Instance?.ShowText(board.evebalance ? "已开启" : "已关闭", 2f, -400f);
    }

    private EveManager ResolveEveManager(bool create)
    {
        var eve = GetComponent<EveManager>();
        var board = Board.Instance;
        if (eve != null || board == null) return eve;
        eve = board.GetComponent<EveManager>();
        return eve != null || !create ? eve : board.gameObject.AddComponent<EveManager>();
    }

    public void ChangeString(string name)
    {
        foreach (var label in levelName)
            if (label != null) label.text = name ?? string.Empty;
    }

    public void EditMode() => ShowOptions("CustomOptions", true);
    public void EveMode()
    {
        ShowOptions("EveOptions", false);
        ResolveEveManager(true)?.StartEveMode();
    }

    public void NewEveMode()
    {
        ShowOptions("NewEveOptions", false);
        ResolveEveManager(true)?.StartNewEveMode();
        GameAPP.PlaySound(26);
    }

    public void NormalMode() => ShowOptions(null, false);

    public void PauseGame() => UIMgr.EnterPauseMenu(0);

    public void QuickSelect()
    {
        if (zombieLibary != null) zombieLibary.SetActive(false);
        if (plantLibrary != null) plantLibrary.SetActive(false);
    }

    public void SelectAll()
    {
        var hud = InGameUI_IZ.Instance;
        if (hud == null) return;
        hud.customCards = hud.zombieCards.Where(card => card != null)
            .Select(card => (ZombieType)card.theZombieType).Distinct().ToList();
        QuickSelect();
    }

    public void SetDropSun(TMP_InputField field)
    {
        if (Board.Instance?.config != null && field != null && int.TryParse(field.text, out int count))
            Board.Instance.config.izDropCount = Mathf.Max(0, count);
    }

    public void SetSun(TMP_InputField field)
    {
        if (Board.Instance != null && field != null && int.TryParse(field.text, out int amount))
            Board.Instance.theSun = Mathf.Max(0, amount);
    }

    private void SetLevelName()
    {
        string description = "我是僵尸";
        if (GameLevel.LevelManager.TryGetLevelData(LevelType.IZ, GameAPP.theBoardLevel, out var data)
            && !string.IsNullOrWhiteSpace(data.Name)) description = data.Name;
        ChangeString(description);
    }

    private void ShowOptions(string options, bool showLibrary)
    {
        foreach (var key in new[] { "EveOptions", "CustomOptions", "NewEveOptions" })
        {
            var panel = Round17MenuBindings.Find(transform, key);
            if (panel != null) panel.gameObject.SetActive(key == options);
        }
        if (zombieLibary != null) zombieLibary.SetActive(showLibrary);
        if (plantLibrary != null) plantLibrary.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
