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

public class GodShootingMenu : BaseMenu
{
    private PlantType selectedBasePlant = PlantType.Nothing;
    public GameObject sampleCardPrefab;
    public Transform basePlantsContainer;
    public Transform content;
    public GameObject sampleLayout;
    public GameObject sampleRoute;
    private readonly Dictionary<PlantType, GameObject> routes = new Dictionary<PlantType, GameObject>();
    private readonly Dictionary<PlantType, TextMeshProUGUI> yellowText = new Dictionary<PlantType, TextMeshProUGUI>();

    public GodShootingMenu()
    {
    }
    private void InitBasePlant()
    {
        if (basePlantsContainer == null || sampleCardPrefab == null) return;
        var evos = GodEvolution.Evolutions;
        if (evos == null) return;

        foreach (var kv in evos)
        {
            var basePt = kv.Key;
            if (selectedBasePlant == PlantType.Nothing) selectedBasePlant = basePt;

            var cardGo = Instantiate(sampleCardPrefab, basePlantsContainer, false);
            cardGo.name = $"Base_{basePt}";
            cardGo.GetComponent<TheCard>()?.SetIcon(basePt);
            cardGo.SetActive(true);
            var cardUi = cardGo.GetComponent<CardUI>();
            if (cardUi != null) cardUi.thePlantType = basePt;
            var almanacCard = cardGo.GetComponent<AlmanacCardUI>();
            if (almanacCard != null)
            {
                almanacCard.PlantType = basePt;
                almanacCard.onClick = _ => ShowRoutes(basePt);
            }
            var btn = cardGo.GetComponent<Button>();
            if (btn == null)
            {
                btn = cardGo.gameObject.AddComponent<Button>();
            }
            btn.onClick.AddListener(() => ShowRoutes(basePt));
        }
    }
    private void InitRoutes()
    {
        if (content == null || sampleLayout == null || sampleRoute == null) return;
        var evos = GodEvolution.Evolutions;
        if (evos == null) return;

        sampleLayout.SetActive(false);
        sampleRoute.SetActive(false);

        foreach (var kv in evos)
        {
            var basePt = kv.Key;
            var evoData = kv.Value;
            if (evoData == null) continue;

            var layoutGo = Instantiate(sampleRoute, content, false);
            layoutGo.name = $"Routes_{basePt}";
            layoutGo.SetActive(false);
            routes[basePt] = layoutGo;

            var label = layoutGo.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) yellowText[basePt] = label;

            var routeList = evoData.GetRoutes();
            if (routeList == null) continue;
            int chosen = GodManager.godData != null ? GodManager.godData.GetRouteChoice(basePt) : 0;

            for (int r = 0; r < routeList.Count; r++)
            {
                var route = routeList[r];
                if (route == null) continue;
                var routeGo = Instantiate(sampleLayout, layoutGo.transform, false);
                routeGo.name = $"Route_{r + 1}";
                routeGo.SetActive(true);

                int routeIndex = r;
                string routeName = string.IsNullOrEmpty(route.routeName) ? $"路线 {r + 1}" : route.routeName;
                var routeLabel = routeGo.GetComponentInChildren<TextMeshProUGUI>(true);
                if (routeLabel != null)
                {
                    routeLabel.text = routeName;
                    if (r == chosen && yellowText.ContainsKey(basePt)) yellowText[basePt].text = $"当前选择：{routeName}";
                }

                void SelectRoute()
                {
                    GodManager.godData?.SetRouteChoice(basePt, routeIndex);
                    GodManager.SaveRoutes();
                    if (yellowText.TryGetValue(basePt, out var yt) && yt != null)
                        yt.text = $"当前选择：{routeName}";
                    GameAPP.PlaySound(29);
                }

                if (sampleCardPrefab != null && route.stages != null)
                {
                    var stageCards = routeGo.transform.Find("StageCards") ?? routeGo.transform.Find("Cards")
                        ?? routeGo.transform;
                    foreach (var st in route.stages)
                    {
                        var stGo = Instantiate(sampleCardPrefab, stageCards, false);
                        stGo.name = $"Stage_{st}";
                        if (stGo.TryGetComponent<TheCard>(out var stageCard))
                        {
                            stageCard.SetIcon(st);
                            stageCard.clickEvent ??= new UnityEvent<TheCard>();
                            stageCard.clickEvent.AddListener(_ => SelectRoute());
                        }
                        stGo.SetActive(true);
                        var ac = stGo.GetComponent<AlmanacCardUI>();
                        if (ac != null) ac.PlantType = st;
                    }
                }

                var routeBtn = routeGo.GetComponent<Button>();
                if (routeBtn == null)
                {
                    routeBtn = routeGo.AddComponent<Button>();
                }
                routeBtn.onClick.AddListener(SelectRoute);
            }
        }
    }
    private void ShowRoutes(PlantType thePlantType)
    {
        selectedBasePlant = thePlantType;
        foreach (var kv in routes)
        {
            if (kv.Value != null)
                kv.Value.SetActive(kv.Key == thePlantType);
        }
    }
    private void Start()
    {
        GodManager.LoadRoutes();
        if (GodEvolution.Evolutions.ContainsKey(GodManager.godData.selectedPlant))
            selectedBasePlant = GodManager.godData.selectedPlant;
        InitBasePlant();
        InitRoutes();
        if (selectedBasePlant != PlantType.Nothing)
            ShowRoutes(selectedBasePlant);
        if (sampleCardPrefab != null) sampleCardPrefab.SetActive(false);
    }
}
