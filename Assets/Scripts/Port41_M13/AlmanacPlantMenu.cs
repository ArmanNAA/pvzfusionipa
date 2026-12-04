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

public class AlmanacPlantMenu : AlmanacSecondMenu
{
    [Header("卡牌设置")]
    public RectTransform basicCardHead2;
    [Header("图鉴展示项")]
    public AlmanacPlantWindow window;
    public GameObject button_lookMix;
    public GameObject button_lookBack;
    [Header("资源")]
    public GameObject cardPrefab;
    [Header("其他显示")]
    public TextMeshProUGUI tips;
    public UnityEvent<AlmanacCardUI> onClickPlantCard;
    private readonly Stack<(PlantType source, bool recipe, PlantType plant, Func<PlantType, bool> filter, string query)> plantStack =
        new Stack<(PlantType, bool, PlantType, Func<PlantType, bool>, string)>();
    private Func<PlantType, bool> eventSelection;
    private Func<PlantType, bool> activeFilter = _ => true;
    private const float SearchDelay = 0.3f;
    private string query = string.Empty;
    private string pendingQuery;
    private float searchAt;
    private TMP_InputField search;

    protected override void Awake()
    {
        base.Awake();
        if (!Application.isPlaying) return;
        if (Application.isMobilePlatform && button_lookBack != null)
        {
            var backLabel = button_lookBack.transform.Find("text_1")?.GetComponent<TMP_Text>();
            if (backLabel != null) backLabel.text = "返回";
        }
        search = GetComponentInChildren<TMP_InputField>(true);
        foreach (var button in GetComponentsInChildren<UIButton>(true))
        {
            switch (button.name)
            {
                case "LookRecipe":
                    button.clickEvent = new UnityEvent();
                    button.clickEvent.AddListener(LookRecipe);
                    button.gameObject.SetActive(true);
                    break;
                case "LookUse":
                    button.clickEvent = new UnityEvent();
                    button.clickEvent.AddListener(LookMix);
                    button.gameObject.SetActive(true);
                    break;
            }
        }
        UseCardScroll();
        LookFirst();
        if (window != null) window.InitWindow(PlantType.Peashooter);
    }

    public void BackLook()
    {
        if (plantStack.Count == 0)
        {
            LookFirst();
            return;
        }
        var previous = plantStack.Pop();
        activeFilter = previous.filter;
        SetSearchText(previous.query);
        RefreshCards();
        window?.InitWindow(previous.plant);
    }
    public void ClassicMix(PlantType thePlantType)
    {
        var results = new HashSet<PlantType>();
        foreach (int other in GameAPP.plantPrefab.GetRegisteredIds())
        {
            if (MixData.TryGetMix((int)thePlantType, other, out int result, order: false))
                results.Add((PlantType)result);
        }
        OpenLinks(thePlantType, results);
    }
    public void LookBig() => ShowPlants(type => InCategory(type, PlantCategory.BigNutPlants)
        || InCategory(type, PlantCategory.DoubleBoxPlants));
    public void LookColorFul() => ShowPlants(type => InCategory(type, PlantCategory.SpecialCardPlants));
    public void LookFirst() => ShowPlants(_ => true);
    public void LookFly() => ShowPlants(type => InCategory(type, PlantCategory.FlyingPlants));
    public void LookGold() => ShowPlants(type => MatchesName(type, "金"));
    public void LookIron() => ShowPlants(type => MatchesName(type, "铁"));
    public void LookMagnet() => ShowPlants(type => InCategory(type, PlantCategory.MagnetPlants));
    public void LookMix()
    {
        if (window == null) return;
        var current = window.currentPlantType;
        OpenLinks(current, new HashSet<PlantType>(ElementUpgrade.GetPossibleUpgradeTypes(current, false)));
    }

    private void LookRecipe()
    {
        if (window != null) LookRecipe(window.currentPlantType);
    }

    private void LookRecipe(PlantType plant)
    {
        var recipes = PlantMixTreeManager.GetParents(plant);
        var sources = new HashSet<PlantType>(recipes.SelectMany(recipe => new[] { recipe.ParentA, recipe.ParentB }));
        if (!OpenLinks(plant, sources, recipe: true)) return;
        var names = recipes.Select(recipe => $"{AlmanacMgr.GetPlantName((int)recipe.ParentA)} + {AlmanacMgr.GetPlantName((int)recipe.ParentB)}");
        InGameText.Instance?.ShowText(string.Join("\n", names.Distinct()), 3f, -400f);
    }

    private bool OpenLinks(PlantType plant, HashSet<PlantType> linked, bool recipe = false)
    {
        if (linked.Count == 0 || plantStack.Any(previous => previous.source == plant && previous.recipe == recipe)) return false;
        plantStack.Push((plant, recipe, window != null ? window.currentPlantType : plant, activeFilter, query));
        activeFilter = linked.Contains;
        SetSearchText(string.Empty);
        if (window != null && window.currentPlantType != plant) window.InitWindow(plant);
        RefreshCards();
        return true;
    }
    public void LookNut() => ShowPlants(TypeMgr.IsNut);
    public void LookRed() => ShowPlants(type => InCategory(type, PlantCategory.RedPlant));
    public void LookSuper() => ShowPlants(type => Lawnf.IsSuperPlant((int)type));
    public void LookTower() => ShowPlants(type => MatchesName(type, "塔防"));
    public void LookTravelUlti(bool isStrongUltimate)
    {
        var types = new HashSet<PlantType>(TravelHelper.GetAllUltimatePlantTypes(isStrongUltimate, true));
        ShowPlants(types.Contains);
    }
    public void LookUlti() => ShowPlants(Lawnf.IsUltiPlant);
    public void LookUnlocked() => ShowPlants(type => EvolutionCardIndex.IsKnownInAlmanac((int)type));
    public void LookWater() => ShowPlants(TypeMgr.IsWaterPlant);
    public void LookWhite() => ShowPlants(type => InCategory(type, PlantCategory.WhiteCardPlants));
    public void RefreshEventSelection(AlmanacCardUI card)
    {
        if (card == null)
        {
            RefreshEventSelection();
            return;
        }
        if (card.shadowMask != null)
            card.shadowMask.enabled = !EvolutionCardIndex.IsKnownInAlmanac((int)card.PlantType);
    }
    public void RefreshEventSelection() => LookFirst();

    public void SearchChanged(TMP_InputField inputField)
    {
        string nextQuery = inputField != null ? inputField.text.Trim() : string.Empty;
        pendingQuery = query == nextQuery ? null : nextQuery;
        searchAt = Time.unscaledTime + SearchDelay;
    }

    private void Update()
    {
        if (pendingQuery == null || Time.unscaledTime < searchAt) return;
        query = pendingQuery;
        pendingQuery = null;
        RefreshCards();
    }

    public override void OnHide() => SetSearchText(query);

    public void SelectCard(AlmanacCardUI card)
    {
        if (card == null) return;
        if (eventSelection?.Invoke(card.PlantType) == true)
        {
            PopMenuWithAnim();
            return;
        }
        window?.InitWindow(card.PlantType);
        onClickPlantCard?.Invoke(card);
    }

    public void SetEventSelection(Func<PlantType, bool> selected)
    {
        eventSelection = selected;
        RefreshEventSelection();
    }

    public void ShowPlants(Func<PlantType, bool> condition)
    {
        plantStack.Clear();
        activeFilter = condition ?? (_ => true);
        SetSearchText(string.Empty);
        RefreshCards();
    }

    private void RefreshCards()
    {
        var entries = GameAPP.plantPrefab.GetRegisteredIds()
            .Where(id => id != 217 && id != 3000)
            .Select(id => (PlantType)id)
            .Where(activeFilter);
        if (query.Length > 0)
            entries = int.TryParse(query, out int id) ? entries.Where(type => (int)type == id)
                : entries.Where(type => MatchesName(type, query) || type.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        var grid = plantStack.Count > 0 && basicCardHead2 != null ? basicCardHead2
            : basicCardHead != null ? basicCardHead : basicCardContent;
        var visible = entries.ToArray();
        if (tips != null)
        {
            tips.gameObject.SetActive(visible.Length == 0 && query.Length > 0);
            if (visible.Length == 0) tips.text = "没有匹配的条目";
        }
        if (basicCardHead != null) basicCardHead.gameObject.SetActive(grid == basicCardHead);
        if (basicCardHead2 != null) basicCardHead2.gameObject.SetActive(grid == basicCardHead2);
        if (button_lookBack != null) button_lookBack.SetActive(plantStack.Count > 0);
        ReplaceCards(cardPrefab, grid, visible, (card, type) =>
        {
            card.PlantType = type;
            if (eventSelection == null) card.onAlternateClick = selected => LookRecipe(selected.PlantType);
        }, SelectCard);
    }

    private void SetSearchText(string value)
    {
        pendingQuery = null;
        query = value;
        if (search != null) search.SetTextWithoutNotify(value);
    }

    private static bool InCategory(PlantType type, PlantCategory category) =>
        TypeConfiguration.HasPlantCategory((int)type, category);

    private static bool MatchesName(PlantType type, string search) =>
        AlmanacMgr.GetPlantName((int)type).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
}
