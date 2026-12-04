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

public class Money : MonoBehaviour
{
    public static Money Instance;
    public Transform moneyPos;
    public TextMeshProUGUI textMesh;
    public TextMeshProUGUI beanCount;
    public TextMeshProUGUI beanCount2;
    public GameObject count;
    private Board board;
    private readonly Dictionary<PlantType, PlantType> plantUpgrades = new Dictionary<PlantType, PlantType>();

    public Money()
    {
        plantUpgrades = new Dictionary<PlantType, PlantType>
        {
            { (PlantType)1134, (PlantType)1135 },
            { (PlantType)1138, (PlantType)1139 },
            { (PlantType)1145, (PlantType)1146 },
            { (PlantType)1141, (PlantType)1142 },
            { PlantType.SilverPot, PlantType.GoldPot },
            { PlantType.SilverSunflower, PlantType.GoldSunflower },
            { (PlantType)1143, (PlantType)1144 },
            { (PlantType)1251, (PlantType)1252 },
            { (PlantType)1284, (PlantType)1285 },
            { (PlantType)1367, (PlantType)1368 },
            { (PlantType)1449, (PlantType)1450 },
            { (PlantType)1502, (PlantType)1503 },
            { PlantType.SilverCaltrop, PlantType.GoldCaltrop },
            { PlantType.SilverThreePeater, PlantType.GoldThreePeater },
        };
    }
    private void Awake()
    {
        Instance = this;
        if (board == null) board = Board.Instance;
        foreach (var graphic in GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
    }
    public void EnableMoneyBank()
    {
        gameObject.SetActive(true);
        if (count != null) count.SetActive(true);
    }
    private static int GetSuperSkillCost(PlantType thePlantType)
    {
        switch ((int)thePlantType)
        {
            case 1514:
                return 500;
            case 235:
            case 954:
            case 1139:
            case 1252:
            case 1368:
            case 1503:
                return 3000;
            case 1144:
                return 2000;
            case 304:
                return 16000;
            case 302:
            case 916:
            case 934:
            case 955:
            case 1135:
            case 1142:
            case 1146:
            case 1188:
            case 1285:
            case 1447:
            case 1450:
            case 1509:
                return 1000;
            default:
                return int.MaxValue;
        }
    }
    private int GetUpgradeCost(PlantType thePlantType)
    {
        if (board == null) board = Board.Instance;
        switch ((int)thePlantType)
        {
            case 1136:
            {
                int countOnBoard = Lawnf.GetPlantCount((PlantType)1137, board)
                    + Lawnf.GetPlantCount((PlantType)936, board)
                    + Lawnf.GetPlantCount((PlantType)950, board);
                int cost = Mathf.Clamp((int)Math.Min(int.MaxValue, (long)Mathf.Pow(2f, countOnBoard) * 2000L), 0, int.MaxValue);
                if (Lawnf.TravelAdvanced((AdvBuff)12) && cost > 8000) cost = 8000;
                return cost;
            }
            case 1187:
            {
                int countOnBoard = Lawnf.GetPlantCount((PlantType)1188, board);
                long raw = (long)Mathf.Pow(2f, countOnBoard) * 3000L;
                return raw > int.MaxValue || raw < 0 ? int.MaxValue : (int)raw;
            }
            case 1251:
                return 6000;
            case 1141:
            case 1502:
                return 3000;
            case 1138:
                return 2000;
            default:
                return 1000;
        }
    }
    public static bool IsGoldPlant(PlantType thePlantType)
    {
        int id = (int)thePlantType;
        if (id is 936 or 950 or 1137) return true;
        return GetSuperSkillCost(thePlantType) != int.MaxValue;
    }
    private static bool HasGoldPotOnTile(Board activeBoard, Plant plant)
    {
        if (activeBoard == null || activeBoard.gridSystem == null || plant == null) return false;
        var grid = activeBoard.gridSystem.GetGrid(plant.thePlantColumn, plant.thePlantRow);
        if (grid == null || grid.plants == null) return false;
        for (int i = 0; i < grid.plants.Count; i++)
        {
            var tilePlant = grid.plants[i];
            if (tilePlant != null && tilePlant.thePlantHealth > 0 && tilePlant.thePlantType is 1137 or 936 or 950)
                return true;
        }
        return false;
    }

    private void OtherSuperSkill(Plant originalPlant)
    {
        if (originalPlant == null) return;
        if (board == null) board = Board.Instance;
        if (board == null || board.gridSystem == null) return;
        if ((int)originalPlant.thePlantType == 1188)
        {
            foreach (var p in Lawnf.GetAllPlants(board).ToArray())
            {
                if (p != null && p != originalPlant && p.thePlantHealth > 0 && p.thePlantType == 1188)
                    p.SuperSkill();
            }
            return;
        }
        if (!HasGoldPotOnTile(board, originalPlant)) return;
        int maxCost = GetSuperSkillCost((PlantType)originalPlant.thePlantType);
        foreach (var p in Lawnf.GetAllPlants(board).ToArray())
        {
            if (p == null || p == originalPlant || p.thePlantHealth <= 0) continue;
            if (!HasGoldPotOnTile(board, p)) continue;
            if (GetSuperSkillCost((PlantType)p.thePlantType) <= maxCost)
                p.SuperSkill();
        }
    }
    public void ReinforcePlant(Plant plant)
    {
        if (plant == null || plant.thePlantHealth <= 0) return;
        if (board == null) board = Board.Instance;
        if (board == null) return;
        int col = plant.thePlantColumn;
        int row = plant.thePlantRow;
        PlantType pType = (PlantType)plant.thePlantType;
        if (plantUpgrades.TryGetValue(pType, out PlantType goldType))
        {
            int upgradeCost = GetUpgradeCost(pType);
            if (board.theMoney < upgradeCost)
            {
                InGameText.Instance?.ShowText($"需要{upgradeCost}金钱", 2f, -400f);
                return;
            }
            plant.Die((int)DieReason.ByMix);
            GameObject createdObj = CreatePlant.Instance != null
                ? CreatePlant.Instance.SetPlant(col, row, (int)goldType, isFreeSet: true)
                : null;
            Plant created = createdObj != null ? createdObj.GetComponent<Plant>() : null;
            if (created == null) return;
            if (created is GoldThreePeater goldThree) goldThree.StartUpgradeSuperSkill();
            else created.SuperSkill();
            UsedEvent(col, row, upgradeCost);
            if (goldType == PlantType.GoldPot && board.gridSystem != null)
            {
                var grid = board.gridSystem.GetGrid(col, row);
                if (grid?.plants != null)
                {
                    foreach (var onPot in grid.plants.ToArray())
                    {
                        if (onPot != null && onPot != created && onPot.thePlantHealth > 0
                            && onPot.thePlantType is 1135 or 1139 or 1142)
                            onPot.SuperSkill();
                    }
                }
            }
            return;
        }

        int skillCost = GetSuperSkillCost(pType);
        if (skillCost == int.MaxValue)
        {
            InGameText.Instance?.ShowText("该植物没有金豆大招", 2f, -400f);
            return;
        }
        if (board.theMoney < skillCost)
        {
            InGameText.Instance?.ShowText($"需要{skillCost}金钱", 2f, -400f);
            return;
        }
        if (plant.SuperSkill())
        {
            UsedEvent(col, row, skillCost);
            OtherSuperSkill(plant);
        }
    }
    private void Update()
    {
        if (board == null) board = Board.Instance;
        if (board == null) return;
        int money = board.theMoney;
        int beans = money / 500;
        if (count != null && count.activeSelf != (money >= 500)) count.SetActive(money >= 500);
        if (textMesh != null) textMesh.text = money.ToString();
        string beanStr = beans > 0 ? $"x{beans}" : string.Empty;
        if (beanCount != null) beanCount.text = beanStr;
        if (beanCount2 != null) beanCount2.text = beanStr;
    }
    private void UsedEvent(int theColumn, int theRow, int cost)
    {
        if (board != null) board.theMoney = Mathf.Max(0, board.theMoney - cost);
        CreateParticle.SetParticle((int)ParticleType.PrizeSplat, new Vector3(Lawnf.GetBoxXFromColumn(theColumn), Lawnf.GetBoxYFromRow(theRow), 0f), Mathf.Clamp(theRow, 0, 5));
    }
}
