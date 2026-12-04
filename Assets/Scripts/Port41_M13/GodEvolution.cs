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

public static class GodEvolution
{
    private static Dictionary<PlantType, PlantEvolutionData> currentPlantEvolutions = new Dictionary<PlantType, PlantEvolutionData>();
    private static readonly Dictionary<PlantType, PlantEvolutionData> originalPlantEvolutions = new Dictionary<PlantType, PlantEvolutionData>();
    public static Dictionary<PlantType, PlantEvolutionData> Evolutions
    {
        get
        {
            if ((currentPlantEvolutions == null || currentPlantEvolutions.Count == 0) &&
                (originalPlantEvolutions == null || originalPlantEvolutions.Count == 0))
            {
                LoadFromJson();
            }
            if (currentPlantEvolutions != null && currentPlantEvolutions.Count > 0)
                return currentPlantEvolutions;
            return originalPlantEvolutions;
        }
        set
        {
            currentPlantEvolutions = value;
        }
    }

    public static PlantType GetBasePlant(PlantType plantType)
    {
        var evos = Evolutions;
        if (evos != null)
        {
            foreach (var kv in evos)
            {
                if (kv.Key == plantType) return kv.Key;
                var routes = kv.Value?.GetRoutes();
                if (routes != null)
                {
                    foreach (var r in routes)
                    {
                        if (r?.stages != null && r.stages.Contains(plantType))
                            return kv.Key;
                    }
                }
            }
        }
        return plantType;
    }
    public static PlantEvolutionData GetPlantEvolution(PlantType plantType)
    {
        var evos = Evolutions;
        if (evos == null) return null;
        if (evos.TryGetValue(plantType, out var direct)) return direct;
        foreach (var kv in evos)
        {
            var routes = kv.Value?.GetRoutes();
            if (routes == null) continue;
            foreach (var r in routes)
            {
                if (r?.stages != null && r.stages.Contains(plantType))
                    return kv.Value;
            }
        }
        return null;
    }
    private static void InitEvolutionData() => LoadFromJson();
    public static void LoadDynamicFromConfig(EvolutionConfig config)
    {
        if (config?.plants == null) return;
        if (currentPlantEvolutions == null) currentPlantEvolutions = new Dictionary<PlantType, PlantEvolutionData>();
        currentPlantEvolutions.Clear();
        foreach (var entry in config.plants)
        {
            if (entry?.value == null) continue;
            if (Enum.TryParse<PlantType>(entry.key, true, out var pt))
                currentPlantEvolutions[pt] = new DynamicPlantEvolutionData(entry.value.basePlant, entry.value.routes);
        }
    }
    private static void LoadFromJson()
    {
        var cfg = PlantEvolution.PlantEvolutionConfigLoader.LoadConfig();
        if (cfg?.plants == null || cfg.plants.Count == 0)
        {
            Debug.LogError("无法加载植物进化配置文件！请检查 Assets/Resources/PlantEvolutionData.json");
            return;
        }
        if (currentPlantEvolutions == null) currentPlantEvolutions = new Dictionary<PlantType, PlantEvolutionData>();
        currentPlantEvolutions.Clear();
        originalPlantEvolutions.Clear();
        int loaded = 0;
        foreach (var entry in cfg.plants)
        {
            if (entry?.value == null) continue;
            if (!Enum.TryParse<PlantType>(entry.key, true, out var pt))
            {
                Debug.LogWarning("无法解析植物类型: " + entry.key);
                continue;
            }
            currentPlantEvolutions[pt] = new DynamicPlantEvolutionData(entry.value.basePlant, entry.value.routes);
            originalPlantEvolutions[pt] = new DynamicPlantEvolutionData(entry.value.basePlant, entry.value.routes);
            loaded++;
        }
        Debug.Log($"从 JSON 加载了 {loaded} 个植物的进化数据");
    }
    public static void ReloadConfig()
    {
        Evolutions?.Clear();
        PlantEvolution.PlantEvolutionConfigLoader.ReloadConfig();
        LoadFromJson();
        Debug.Log("植物进化配置已重新加载");
    }
}
