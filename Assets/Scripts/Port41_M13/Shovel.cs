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

public class Shovel : InGameTool
{
    public static Shovel Instance;

    public Shovel()
    {
    }
    private void Awake()
    {
        Instance = this;
        if (board == null) board = Board.Instance;
    }
    public override bool OnClick(Mouse mouse)
    {
        if (!avaliable) return false;
        Use(mouse);
        return true;
    }
    protected virtual void OnUpdate()
    {
        if (board == null) board = Board.Instance;
        if (board != null && board.isTowerDefense)
        {
            CD = fullCD;
            avaliable = true;
            if (cdMask != null) cdMask.fillAmount = 0f;
            return;
        }
        if (fullCD > 0f && !avaliable)
        {
            CD = Mathf.MoveTowards(CD, fullCD, Time.deltaTime);
            if (cdMask != null) cdMask.fillAmount = 1f - Mathf.Clamp01(CD / fullCD);
            if (CD >= fullCD) avaliable = true;
        }
        else if (cdMask != null)
        {
            cdMask.fillAmount = 0f;
        }
    }
    private static void PayBackSun(Plant plant)
    {
        if (plant.thePlantType == 912 || plant.thePlantType == 1082) return;

        int level = plant.GetLevel();
        int costPerLevel = plant.thePlantType < 200 ? 50 : Lawnf.IsUltiPlant(plant.thePlantType) ? 1500 : 150;
        int upgradeCost = costPerLevel * level * (level + 1) / 2;
        var items = CreateItem.Instance;
        if (items == null) return;
        for (int i = 0; i < upgradeCost / 50 + 4; i++)
            items.SetCoin(plant.thePlantColumn, plant.thePlantRow, (int)ItemType.NormalSun, 0, freeSet: true);
    }

    internal static void RemovePlant(Plant plant)
    {
        if (plant == null || plant.thePlantHealth <= 0) return;

        var lawn = plant.board;
        plant.Die((int)DieReason.ByShovel);
        if (lawn != null)
        {
            if ((AdvantureData.Instance?.CheckTalent(TalentType.人工栽培) ?? false)
                && PlantDataManager.GetPlantData((PlantType)plant.thePlantType).cardPrice > 0)
            {
                var item = CreateItem.Instance?.SetCoin(plant.thePlantColumn, plant.thePlantRow, (int)ItemType.LittleSun, 0);
                if (item != null && item.TryGetComponent<Coin>(out var sun))
                    sun.sunPrice = Lawnf.TravelAdvanced(1002) ? 15 : 5;
            }
            if (lawn.boardTag.isHappyRandom) PayBackSun(plant);
        }
        GameAPP.PlaySound(23, 0.5f, 1f);
    }

    public void ReturnPlantToGarden(Plant plant)
    {
        if (plant == null) return;
        var data = GardenData.GetData();
        data?.CreatePlantData((PlantType)plant.thePlantType, Mathf.Clamp(plant.thePlantColumn, 0, GardenData.PageColumn - 1), Mathf.Clamp(plant.thePlantRow, 0, GardenData.PageRow - 1), 0);
        data?.Save("ShovelReturn");
    }
    public override void Use(Mouse mouse)
    {
        if (board == null) board = Board.Instance;
        if (mouse != null && board != null)
        {
            mouse.ClearItemOnMouse();
            RemovePlant(mouse.PlantUnderTool());
        }
        base.Use(mouse);
    }
}
