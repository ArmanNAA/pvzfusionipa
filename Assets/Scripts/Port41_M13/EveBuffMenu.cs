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

public class EveBuffMenu : BaseMenu
{
    public List<EveOptionWindow> windows = new List<EveOptionWindow>();
    public bool look;
    public int lookRow;
    public GameObject quitButton;
    private IZBottomMenu hiddenToolbar;
    private bool draftCompleted;
    private Board openingBoard;
    private EveManager openingManager;

    public EveBuffMenu()
    {
    }
    private void InitWindows()
    {
        var data = EveManager.Instance?.newEveData;
        int row = data?.selectedRow ?? 0;
        var options = new[] { EveBuff.强力打击, EveBuff.火焰支援, EveBuff.寒冰支援, EveBuff.坚如磐石, EveBuff.南瓜护卫 }
            .Concat(Enum.GetValues(typeof(EveBuff)).Cast<EveBuff>()).Distinct()
            .Where(buff => data == null || !data.CheckBuff(buff, row)).ToList();
        for (int i = 0; i < windows.Count; i++)
        {
            var window = windows[i];
            if (window == null) continue;
            window.gameObject.SetActive(i < options.Count);
            if (i >= options.Count) continue;
            window.SetType(options[i]);
            window.Interactable = data != null;
        }
    }

    private void LookWindow()
    {
        var data = EveManager.Instance?.newEveData;
        var buffs = data != null && lookRow >= 0 && lookRow < data.eveBuffs.Count
            ? data.eveBuffs[lookRow] : null;
        for (int i = 0; i < windows.Count; i++)
        {
            var window = windows[i];
            if (window == null) continue;
            window.Interactable = false;
            bool hasBuff = buffs != null && i < buffs.Count;
            window.gameObject.SetActive(hasBuff || i == 0);
            if (hasBuff)
            {
                window.SetType(buffs[i]);
                window.SelectedByRow(lookRow);
            }
            else if (i == 0)
            {
                window.ShowEmptyRow(lookRow);
            }
        }
    }
    public override void OnExit()
    {
        if (!draftCompleted || look || openingBoard == null || openingBoard != Board.Instance) return;
        var status = (GameAPP.GameStatus)GameAPP.theGameStatus;
        if (status != GameAPP.GameStatus.OpenOptions && status != GameAPP.GameStatus.Pause) return;
        Time.timeScale = GameAPP.config != null && GameAPP.config.gameSpeed > 0f ? GameAPP.config.gameSpeed : 1f;
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        if (openingManager != null && openingManager == EveManager.Instance)
            openingManager.ResumeAfterBuffPanel();
    }
    private void PerformAISelection(int row)
    {
        var data = EveManager.Instance?.newEveData;
        if (data == null) return;
        if (windows != null)
        {
            var available = windows.FindAll(w => w != null && w.gameObject.activeInHierarchy
                && !w.selected && !data.CheckBuff(w.buffType, row));
            if (available.Count > 0)
            {
                SelectOptionGiveRow(available.GetRandom(), row);
                return;
            }
        }
        var all = Enum.GetValues(typeof(EveBuff)).Cast<EveBuff>().ToList();
        all.RemoveAll(b => data.CheckBuff(b, row));
        if (all.Count > 0) data.GetBuff(all.GetRandom(), row);
    }
    private void PerformSelectionsAfterPlayer()
    {
        var eve = EveManager.Instance;
        int playerRow = eve?.newEveData != null ? Mathf.Clamp(eve.newEveData.selectedRow, 0, 4) : 0;
        var rows = new List<int>();
        for (int r = 0; r < 5; r++) if (r != playerRow) rows.Add(r);
        var points = eve?.newEveData?.points;
        if (points != null)
            rows.Sort((a, b) => points.ElementAtOrDefault(b).CompareTo(points.ElementAtOrDefault(a)));
        for (int i = 0; i < rows.Count; i++) PerformAISelection(rows[i]);
    }
    public void SelectOption(EveOptionWindow window)
    {
        var data = EveManager.Instance?.newEveData;
        if (look || data == null || window == null || !window.isActiveAndEnabled || !window.Interactable
            || !windows.Contains(window) || openingBoard != Board.Instance || openingManager != EveManager.Instance
            || !UIModalInput.CanReceive(this)) return;
        SelectOptionGiveRow(window, data.selectedRow);
        PerformSelectionsAfterPlayer();
        draftCompleted = true;
        GameAPP.PlaySound(14);
        PopMenu();
    }
    public override void PopMenu()
    {
        if (look || draftCompleted || openingBoard == null || openingBoard != Board.Instance)
            base.PopMenu();
    }

    private void SelectOptionGiveRow(EveOptionWindow window, int row)
    {
        EveManager.Instance?.newEveData?.GetBuff(window.buffType, row);
        window.SelectedByRow(row);
    }

    protected override void Awake()
    {
        base.Awake();
        openingBoard = Board.Instance;
        openingManager = EveManager.Instance;
        UISafeAreaAdapter.Attach(gameObject).UseViewportAnchorsOnly();
        if (!TryGetComponent<Canvas>(out var overlay)) overlay = gameObject.AddComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingLayerName = "UI";
        overlay.sortingOrder = 50;
        if (!TryGetComponent<GraphicRaycaster>(out _)) gameObject.AddComponent<CameraCanvasRaycaster>();

        var shade = EvolutionCardPanel.MakeRect("Eve choice backdrop", transform);
        InGameHudControls.Stretch(shade);
        shade.SetAsFirstSibling();
        var dim = shade.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, .56f);
        dim.raycastTarget = false;

        // The desktop card flip can leave edge-on buttons with oversized
        // hit areas during the paused transition. Use face-forward authored
        // cards so each visible option owns just its own small touch target.
        for (int i = 0; i < windows.Count; i++)
        {
            var window = windows[i];
            if (window == null || !(window.transform is RectTransform card)) continue;
            foreach (var animator in card.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            card.localRotation = Quaternion.identity;
            card.localScale = Vector3.one * .88f;
            card.anchoredPosition = new Vector2((i - (windows.Count - 1) * .5f) * 348f, 8f);
            var hit = window.HitGraphic;
            foreach (var graphic in card.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = graphic == hit;
            if (hit != null) UISafeAreaAdapter.EnsureTouchTarget(hit);
        }

        if (quitButton != null && quitButton.transform is RectTransform quit)
        {
            quit.anchorMin = quit.anchorMax = quit.pivot = new Vector2(.5f, 0f);
            quit.localScale = Vector3.one;
            quit.anchoredPosition = new Vector2(0f, 34f);
            quit.sizeDelta = new Vector2(224f, 60f);
            var duplicate = quit.Find("Text_shadow");
            if (duplicate != null) duplicate.gameObject.SetActive(false);
            if (quit.Find("Text")?.GetComponent<TMP_Text>() is TMP_Text title)
            {
                InGameHudControls.Stretch(title.rectTransform);
                title.alignment = TextAlignmentOptions.Center;
                title.raycastTarget = false;
            }
            if (quitButton.TryGetComponent<UIButton>(out var close))
                UISafeAreaAdapter.EnsureTouchTarget(close.HitGraphic);
        }
    }

    private void OnEnable()
    {
        hiddenToolbar = IZBottomMenu.Instance;
        if (hiddenToolbar != null) hiddenToolbar.SetBuffPickerOpen(true);
    }

    private void OnDisable()
    {
        if (hiddenToolbar != null) hiddenToolbar.SetBuffPickerOpen(false);
        hiddenToolbar = null;
    }

    private void Start()
    {
        if (quitButton != null) quitButton.SetActive(look);
        if (look) LookWindow();
        else InitWindows();
    }
}
