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

public class TravelMenu : BaseMenu
{
    public class TravelConfig
    {
    public ZombieType routeBossType = ZombieType.UltimateGargantuar;
    public TravelDifficulty travelDifficulty;
    public TravelProcess travelProcess;
    
    public TravelConfig() { }
    
    }

    private static TravelConfig _config;
    public ToggleGroup routeGroups;
    public ToggleGroup difficultyGroups;
    public ToggleGroup processGroups;
    public GameObject presetPage;
    public GameObject curstomPage;
    [SerializeField]
    private TravelConfig config;
    private bool inputVaild;

    public static TravelConfig Config
    {
        get
        {
            if (_config == null) _config = new TravelConfig();
            return _config;
        }
    }

    public TravelMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        var back = transform.Find("Goback");
        if (back != null && back.TryGetComponent<Image>(out var image))
        {
            var legacy = back.GetComponent<Advanture_Btn>();
            if (legacy != null) legacy.enabled = false;
            var button = back.gameObject.AddComponent<TheButton>();
            button.image = image;
            if (legacy != null) button.highLightSprite = legacy.highLightSprite;
            button.theEvent = new UnityEvent();
            button.theEvent.AddListener(PopMenu);
        }
    }

    private void OnEnable()
    {
        GetComponent<UISafeAreaAdapter>()?.InvalidateLayout();
    }

    public void LookRoute() => PushMenuUp("TravelLookMenu");

    public void ChangePage()
    {
        if (presetPage == null || curstomPage == null || !UIModalInput.CanReceive(this)) return;
        bool custom = !curstomPage.activeSelf;
        curstomPage.SetActive(custom);
        presetPage.SetActive(!custom);
        GetComponent<UISafeAreaAdapter>()?.InvalidateLayout();
    }
    public void EnterGame()
    {
        if (!UIModalInput.CanReceive(this)) return;
        SetUp();
        if (!inputVaild)
        {
            InGameText.Instance?.ShowText("请选择路线、难度和流程", 2f, -400f);
            return;
        }
        GameAPP.PlaySound(40);
        var checkpoint = SaveInfo.Instance?.GetCustomTravelCheckpoint();
        if (checkpoint == null)
        {
            UIMgr.EnterCustomTravelRound(null, gameObject);
            return;
        }
        if (UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu, out var menu) == null) return;
        menu.RegisterWindow(2);
        menu.SetCancelable(true);
        menu.SetRefreshable(false);
        menu.RegisterOption("继续旅行", $"第 {checkpoint.boardData.theCurrentSurvivalRound} 轮",
            () => UIMgr.EnterCustomTravelRound(checkpoint, gameObject));
        menu.RegisterOption("开始新旅行", "替换定制旅行的当前存档",
            () => UIMgr.EnterCustomTravelRound(null, gameObject));
        menu.CenterWindows();
    }

    public void SetUp()
    {
        inputVaild = false;
        if (!TryReadToggle(routeGroups, out ZombieType boss) || !TravelDictionary.travelPackages.ContainsKey(boss)
            || !TryReadToggle(difficultyGroups, out TravelDifficulty difficulty)
            || !TryReadToggle(processGroups, out TravelProcess process)) return;
        config = new TravelConfig
        {
            routeBossType = boss,
            travelDifficulty = difficulty,
            travelProcess = process
        };
        _config = config;
        inputVaild = true;
    }

    private static bool TryReadToggle<T>(ToggleGroup group, out T value) where T : struct, Enum
    {
        value = default;
        var toggle = group != null ? group.GetFirstActiveToggle() : null;
        if (toggle == null) return false;
        if (Enum.TryParse(toggle.name, true, out value) && Enum.IsDefined(typeof(T), value)) return true;
        return Enum.TryParse(toggle.transform.parent?.name, true, out value) && Enum.IsDefined(typeof(T), value);
    }
}
