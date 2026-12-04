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

namespace PlantEvolution
{
    public class PlantEvolutionConfigLoader
    {
        [Serializable]
        public class EvolutionConfig
        {
        public List<PlantConfigEntry> plants;
        
        public EvolutionConfig() { }
        
        }

        [Serializable]
        public class PlantConfigEntry
        {
        public string key;
        public PlantEvolutionConfig value;
        
        public PlantConfigEntry() { }
        
        }

        [Serializable]
        public class PlantEvolutionConfig
        {
        public string basePlant;
        public List<RouteConfig> routes;
        
        public PlantEvolutionConfig() { }
        
        }

        [Serializable]
        public class RouteConfig
        {
        public string routeName;
        public List<StageConfig> stages;
        public List<int> stageCost;
        
        public RouteConfig() { }
        
        }

        [Serializable]
        public class StageConfig
        {
        public string plantType;
        public int attackDamage;
        public float attackInterval;
        public int maxHealth;
        public int attackSpeedAdder;
        
        public StageConfig() { }
        
        }

        private static EvolutionConfig _cachedConfig;

        public PlantEvolutionConfigLoader()
        {
        }
        public static EvolutionConfig LoadConfig()
        {
            if (_cachedConfig != null) return _cachedConfig;
            ReloadConfig();
            return _cachedConfig;
        }
        public static void ReloadConfig()
        {
            var file = Resources.Load<TextAsset>("PlantEvolutionData");
            _cachedConfig = file != null ? JsonUtility.FromJson<EvolutionConfig>(file.text) : null;
            if (_cachedConfig == null) _cachedConfig = new EvolutionConfig();
            if (_cachedConfig.plants == null) _cachedConfig.plants = new List<PlantConfigEntry>();
        }
    }
}
