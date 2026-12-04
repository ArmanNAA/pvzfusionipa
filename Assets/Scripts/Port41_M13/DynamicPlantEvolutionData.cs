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
using System.IO;
using System.Text.RegularExpressions;

public class DynamicPlantEvolutionData : PlantEvolutionData
{
    private string basePlantStr;
    private List<RouteConfig> routes = new List<RouteConfig>();
    private Dictionary<PlantType, StageConfig> stageProperties = new Dictionary<PlantType, StageConfig>();

    public DynamicPlantEvolutionData(string basePlantStr, List<RouteConfig> routes)
    {
        this.basePlantStr = basePlantStr;
        this.routes = routes ?? new List<RouteConfig>();
        ParseStageProperties();
    }
    public override PlantType GetBasePlant()
    {
        if (!string.IsNullOrEmpty(basePlantStr) && Enum.TryParse<PlantType>(basePlantStr, out var pt))
            return pt;
        return (PlantType)(-1);
    }
    public override List<PlantEvolutionRoute> GetRoutes()
    {
        var result = new List<PlantEvolutionRoute>();
        if (routes == null) return result;
        foreach (var rc in routes)
        {
            if (rc == null) continue;
            var r = new PlantEvolutionRoute
            {
                routeName = rc.routeName,
                stageCost = rc.stageCost != null ? new List<int>(rc.stageCost) : new List<int>(),
            };
            if (rc.stages != null)
            {
                foreach (var sc in rc.stages)
                {
                    if (sc != null && Enum.TryParse<PlantType>(sc.plantType, out var spt))
                        r.stages.Add(spt);
                }
            }
            result.Add(r);
        }
        return result;
    }
    private void ParseStageProperties()
    {
        if (stageProperties == null) stageProperties = new Dictionary<PlantType, StageConfig>();
        stageProperties.Clear();
        if (routes == null) return;
        foreach (var rc in routes)
        {
            if (rc?.stages == null) continue;
            foreach (var sc in rc.stages)
            {
                if (sc == null || string.IsNullOrEmpty(sc.plantType)) continue;
                if (Enum.TryParse<PlantType>(sc.plantType, out var pt))
                    stageProperties[pt] = sc;
                else
                    Debug.LogWarning("无法解析植物类型: " + sc.plantType);
            }
        }
    }
    public override void ReinforcePlant(Plant plant)
    {
        if (plant == null || stageProperties == null) return;
        if (!stageProperties.TryGetValue((PlantType)plant.thePlantType, out var sc) || sc == null) return;
        if (sc.maxHealth > 0)
            plant.thePlantMaxHealth = sc.maxHealth;
        plant.thePlantHealth = plant.thePlantMaxHealth;
        if (sc.attackInterval > 0f)
            plant.thePlantAttackInterval = sc.attackInterval;
        if (sc.attackDamage > 0)
            plant.GetExtraState().baseAttackDamageOverride = sc.attackDamage;
        if (sc.attackSpeedAdder > 0)
            plant.attackSpeedAdder = sc.attackSpeedAdder;
        plant.UpdateText();
    }
}
