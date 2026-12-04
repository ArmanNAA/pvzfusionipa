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

public class OptionMenu : BaseMenu
{
    public Toggle strongUltiZombieInRandom;
    public Toggle leaderInRandom;
    public Toggle levelZombieInRandom;
    public Toggle enableBossHealthSlider;
    public Toggle autoEnterGame;
    public Toggle easyTravel;
    public Toggle realEndless;
    public Toggle disableBoardStatistics;
    public Toggle shootingWithoutGlove;
    public Toggle disablelevelTutor;
    public Toggle wheatColor;
    public Toggle disablePreSelectInAdv;
    public Toggle distablexplodeFlash;
    public Toggle disableSolarStarEffect;
    public Toggle disableHealthToData;
    public Toggle showBulletDamage;
    public Toggle disableScreenShake;
    public Toggle damagePop;

    private readonly List<GameObject> cheatButtons = new List<GameObject>();
    private bool cheatButtonsVisible;

    public override void OnExit()
    {
        if (SaveInfo.Instance?.TrySavePlayerData() == false)
            InGameText.EnsureToastHost()?.ShowText("无法保存设置，请重试", 3f, -400f);
    }

    public void OnLockAlmanacMenu()
    {
        GameAPP.PlaySound(19);
        InGameText.EnsureToastHost();
        if (UIResourcesLoader.Push<ConfirmMenu>(UIType.ConfirmMenu, out var cm) == null || cm == null) return;
        cm.SetTitle("你真的要全部解锁吗？\n这可能会影响游戏体验");
        if (cm.activeButton != null)
        {
            cm.activeButton.clickEvent ??= new UnityEvent();
            cm.activeButton.clickEvent.AddListener(() =>
            {
                foreach (int id in Enum.GetValues(typeof(PlantType)))
                {
                    if (id >= 0)
                    {
                        GameAPP.unlockMixPlant[id] = true;
                        GameAPP.config?.meetPlant_runTime?.Add((PlantType)id);
                    }
                }
                if (SaveInfo.Instance?.TrySavePlayerData() != true)
                {
                    InGameText.EnsureToastHost()?.ShowText("无法保存图鉴，请重试", 3f, -400f);
                    return;
                }
                InGameText.EnsureToastHost()?.ShowText("已解锁全部图鉴", 3f, -400f);
                cm.PopMenu();
            });
        }
    }

    private void Start()
    {
        InGameText.EnsureToastHost();
        var config = GameAPP.config;
        Bind(strongUltiZombieInRandom, config.strongUltiZombieInRandom, value => config.strongUltiZombieInRandom = value);
        Bind(leaderInRandom, config.leaderInRandom, value => config.leaderInRandom = value);
        Bind(levelZombieInRandom, config.levelZombieInRandom, value => config.levelZombieInRandom = value);
        Bind(enableBossHealthSlider, config.enableBossHealthSlider, value => config.enableBossHealthSlider = value);
        Bind(autoEnterGame, config.autoEnterGame, value => config.autoEnterGame = value);
        Bind(easyTravel, config.easyTravel, value => config.easyTravel = value);
        Bind(realEndless, config.realEndless, value => config.realEndless = value);
        Bind(disableBoardStatistics, config.disableBoardStatistics, value => config.disableBoardStatistics = value);
        Bind(shootingWithoutGlove, config.shootingWithoutGlove, value => config.shootingWithoutGlove = value);
        Bind(disablelevelTutor, config.disablelevelTutor, value => config.disablelevelTutor = value);
        Bind(wheatColor, config.wheatColor, value => config.wheatColor = value);
        Bind(disablePreSelectInAdv, config.disablePreSelectInAdv, value => config.disablePreSelectInAdv = value);
        Bind(distablexplodeFlash, config.distablexplodeFlash, value => config.distablexplodeFlash = value);
        Bind(disableSolarStarEffect, config.disableSolarStarEffect, value => config.disableSolarStarEffect = value);
        Bind(disableHealthToData, config.disableHealthToData, value => config.disableHealthToData = value);
        Bind(showBulletDamage, config.showBulletDamage, value => config.showBulletDamage = value);
        Bind(disableScreenShake, config.disableScreenShake, value => config.disableScreenShake = value);
        Bind(damagePop, config.damagePop, value => config.damagePop = value);
        CollectCheatButtons();
        SetCheatButtonsVisible(GameAPP.developerMode);
        AttachCheatRevealTrigger();
    }

    private void CollectCheatButtons()
    {
        cheatButtons.Clear();
        var seen = new HashSet<GameObject>();
        foreach (var btn in GetComponentsInChildren<OptionBtn>(true))
        {
            if (btn != null && (btn.optionType == 1 || btn.optionType == 2 || btn.optionType == 3))
            {
                if (seen.Add(btn.gameObject)) cheatButtons.Add(btn.gameObject);
            }
        }
        foreach (var btn in GetComponentsInChildren<Button>(true))
        {
            if (btn != null && InvokesMethod(btn.onClick, nameof(OnLockAlmanacMenu)) && seen.Add(btn.gameObject))
                cheatButtons.Add(btn.gameObject);
        }
        foreach (var btn in GetComponentsInChildren<UIButton>(true))
        {
            if (btn != null && InvokesMethod(btn.clickEvent, nameof(OnLockAlmanacMenu)) && seen.Add(btn.gameObject))
                cheatButtons.Add(btn.gameObject);
        }
        foreach (var btn in GetComponentsInChildren<UIBtn>(true))
        {
            if (btn != null && InvokesMethod(btn.clickEvent, nameof(OnLockAlmanacMenu)) && seen.Add(btn.gameObject))
                cheatButtons.Add(btn.gameObject);
        }
        foreach (var btn in GetComponentsInChildren<NormalBtn>(true))
        {
            if (btn != null && InvokesMethod(btn.clickEvent, nameof(OnLockAlmanacMenu)) && seen.Add(btn.gameObject))
                cheatButtons.Add(btn.gameObject);
        }
    }

    private static bool InvokesMethod(UnityEventBase unityEvent, string methodName)
    {
        if (unityEvent == null) return false;
        int count = unityEvent.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
        {
            if (string.Equals(unityEvent.GetPersistentMethodName(i), methodName, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    private void SetCheatButtonsVisible(bool visible)
    {
        cheatButtonsVisible = visible;
        for (int i = 0; i < cheatButtons.Count; i++)
        {
            if (cheatButtons[i] != null) cheatButtons[i].SetActive(visible);
        }
    }

    internal void ToggleCheatButtons()
    {
        SetCheatButtonsVisible(!cheatButtonsVisible);
        GameAPP.PlaySound(19);
        InGameText.EnsureToastHost()?.ShowText(cheatButtonsVisible ? "调试选项已显示" : "调试选项已隐藏", 2f, -400f);
    }

    private void AttachCheatRevealTrigger()
    {
        if (cheatButtons.Count == 0) return;
        foreach (var label in GetComponentsInChildren<TMP_Text>(true))
        {
            if (label == null) continue;
            string src = EnglishRuntimeTranslator.SourceText(label)?.Trim();
            if (src == "设置" || string.Equals(src, "Settings", StringComparison.OrdinalIgnoreCase))
            {
                label.raycastTarget = true;
                var trigger = label.gameObject.GetComponent<OptionCheatRevealTrigger>()
                    ?? label.gameObject.AddComponent<OptionCheatRevealTrigger>();
                trigger.menu = this;
                return;
            }
        }
    }

    private static void Bind(Toggle view, bool state, UnityAction<bool> set)
    {
        if (view == null) return;
        view.SetIsOnWithoutNotify(state);
        view.onValueChanged.AddListener(value =>
        {
            if (UIModalInput.CanReceive(view)) set(value);
        });
    }
}

internal sealed class OptionCheatRevealTrigger : MonoBehaviour, IPointerClickHandler
{
    private const int RequiredTaps = 5;
    private const float ResetWindowSeconds = 3f;

    internal OptionMenu menu;
    private int tapCount;
    private float lastTapTime;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (menu == null || !UIModalInput.CanReceive(menu)) return;
        float now = Time.unscaledTime;
        if (now - lastTapTime > ResetWindowSeconds) tapCount = 0;
        lastTapTime = now;
        tapCount++;
        if (tapCount >= RequiredTaps)
        {
            tapCount = 0;
            menu.ToggleCheatButtons();
        }
    }
}
