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
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;
using System.IO;
using System.Text.RegularExpressions;

public class GodManager : MonoBehaviour
{
    public static GodData godData = new GodData();
    public static GodManager Instance;
    public bool custom;
    private bool toggle;
    private readonly Dictionary<PlantType, Plant> currentPlants = new Dictionary<PlantType, Plant>();
    private readonly Dictionary<CardUI, PlantType> cardBaseTypes = new Dictionary<CardUI, PlantType>();

    public GodManager()
    {
    }
    private void Awake()
    {
        Instance = this;
    }
    private const string RoutesFile = "god-evolution-routes.json";

    public static void LoadRoutes() => godData = EvolutionSaveProfiles.Current.LegacySaves().Load<GodData>(RoutesFile);

    public static bool SaveRoutes() => godData != null && EvolutionSaveProfiles.Current.LegacySaves().TrySave(RoutesFile, godData);

    public bool HandlesCard(CardUI card) => card != null && cardBaseTypes.ContainsKey(card);

    public void RegisterStageCard(CardUI card, PlantType root)
    {
        if (card == null) return;
        cardBaseTypes[card] = root;
        UpdatePrice(card, root);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void ClickCard(CardUI card)
    {
        if (card == null || Board.Instance == null) return;
        GameAPP.PlaySound(14);
        var b = Board.Instance;
        if (b.theSun < card.theSeedCost)
        {
            InGameText.Instance?.ShowText("阳光不足", 3f, -400f);
            GameAPP.PlaySound(26, 0.5f, 1.0f);
            return;
        }
        if (!cardBaseTypes.ContainsKey(card))
            cardBaseTypes[card] = GodEvolution.GetBasePlant(card.thePlantType);
        PlantType basePt = cardBaseTypes[card];
        if (currentPlants.TryGetValue(basePt, out var existing) && existing != null && existing.gameObject != null)
        {
            var existingPt = (PlantType)existing.thePlantType;
            if (existingPt == card.thePlantType)
            {
                InGameText.Instance?.ShowText($"场上已经有一个{Lawnf.GetName(existingPt)}了", 3f, -400f);
                GameAPP.PlaySound(26, 0.5f, 1.0f);
                return;
            }
            if (TryGetEvolvedPlant(basePt, existingPt, out var evolved) && evolved == card.thePlantType)
            {
                var go = CreatePlant.Instance != null && GameAPP.plantPrefab[(int)evolved] != null
                    ? CreatePlant.Instance.SetPlant(existing.thePlantColumn, existing.thePlantRow, (int)evolved, isFreeSet: true)
                    : null;
                var newPl = go != null ? go.GetComponent<Plant>() : null;
                if (newPl != null)
                {
                    existing.Die();
                    if (GodEvolution.Evolutions != null && GodEvolution.Evolutions.TryGetValue(basePt, out var evoData))
                        evoData?.ReinforcePlant(newPl);
                    b.UseSun(card.theSeedCost);
                    currentPlants[basePt] = newPl;
                    OnUpdated(card);
                    InGameText.Instance?.ShowText($"升级成功：{Lawnf.GetName(existingPt)} -> {Lawnf.GetName(evolved)}", 3f, -400f);
                    return;
                }
                InGameText.Instance?.ShowText("进化失败，原植物已保留", 3f, -400f);
                return;
            }
            else
            {
                InGameText.Instance?.ShowText($"不能将{Lawnf.GetName(existingPt)}升级为{Lawnf.GetName(card.thePlantType)}", 3f, -400f);
                GameAPP.PlaySound(26, 0.5f, 1.0f);
                return;
            }
        }
        currentPlants.Remove(basePt);
        for (int c = 0; c < b.columnNum; c++)
        {
            for (int r = 0; r < b.rowNum; r++)
            {
                if (Lawnf.Get1x1Plants(c, r).Count == 0 && CreatePlant.Instance != null)
                {
                    var go = CreatePlant.Instance.SetPlant(c, r, (int)card.thePlantType, isFreeSet: true);
                    var pl = go != null ? go.GetComponent<Plant>() : null;
                    if (pl != null)
                    {
                        if (GodEvolution.Evolutions != null && GodEvolution.Evolutions.TryGetValue(basePt, out var evoData))
                            evoData?.ReinforcePlant(pl);
                        b.UseSun(card.theSeedCost);
                        currentPlants[basePt] = pl;
                        OnUpdated(card);
                        InGameText.Instance?.ShowText($"种植了：{Lawnf.GetName(card.thePlantType)}", 3f, -400f);
                        return;
                    }
                }
            }
        }
        InGameText.Instance?.ShowText("没有空位种植植物", 3f, -400f);
        GameAPP.PlaySound(26, 0.5f, 1.0f);
    }
    private void OnUpdated(CardUI card)
    {
        if (card == null) return;
        PlantType basePt = cardBaseTypes != null && cardBaseTypes.TryGetValue(card, out var bp) ? bp : GodEvolution.GetBasePlant(card.thePlantType);
        if (TryGetEvolvedPlant(basePt, card.thePlantType, out var nextType))
        {
            card.ChangeCardSprite(nextType);
            UpdatePrice(card, basePt);
        }
    }

    private static void UpdatePrice(CardUI card, PlantType root)
    {
        var routes = GodEvolution.GetPlantEvolution(root)?.GetRoutes();
        int route = godData?.GetRouteChoice(root) ?? 0;
        if (routes == null || route < 0 || route >= routes.Count) return;
        var selected = routes[route];
        int stage = selected.stages.IndexOf(card.thePlantType);
        if (selected.stageCost != null && stage >= 0 && stage < selected.stageCost.Count)
            card.theSeedCost = Mathf.Max(0, selected.stageCost[stage]);
    }
    private void Start()
    {
        foreach (var tr in Lawnf.GetChilds(transform))
        {
            if (tr == null) continue;
            var card = tr.GetComponent<CardUI>();
            if (card != null && (GodEvolution.Evolutions == null || !GodEvolution.Evolutions.ContainsKey(card.thePlantType)) && !custom)
                UnityEngine.Object.Destroy(tr.gameObject);
        }
        if (GameAPP.theBoardType == 11) toggle = true;
    }
    public static bool TryGetEvolvedPlant(PlantType basePlant, PlantType plantType, out PlantType evolvedType)
    {
        evolvedType = plantType;
        if (godData == null) godData = new GodData();
        int routeIdx = godData.GetRouteChoice(basePlant);
        var evo = GodEvolution.GetPlantEvolution(basePlant);
        var routes = evo?.GetRoutes();
        if (routes == null || routeIdx < 0 || routeIdx >= routes.Count) return false;
        var stages = routes[routeIdx]?.stages;
        if (stages == null || stages.Count == 0) return false;
        int curIdx = stages.IndexOf(plantType);
        if (curIdx < 0)
        {
            if (plantType != basePlant) return false;
            evolvedType = stages[0];
            return true;
        }
        if (curIdx < stages.Count - 1)
        {
            evolvedType = stages[curIdx + 1];
            return true;
        }
        return false;
    }
    private void Update()
    {
        if (GameAPP.theGameStatus == 0 && !toggle)
        {
            toggle = true;
            var cards = InGameUI.Instance != null ? InGameUI.Instance.Cards : null;
            int count = cards != null ? cards.Count : 0;
            if (count > 5)
            {
                InGameText.Instance?.ShowText("选择了超过5株植物，敌方开始出现高阶僵尸", 3f, -400f);
                if (Board.Instance?.boardData != null)
                    Board.Instance.boardData.zombieLevelDic = ZombieLevelDictionary.GetZombieLevelProbabilitySmart(count);
            }
        }
    }
}
