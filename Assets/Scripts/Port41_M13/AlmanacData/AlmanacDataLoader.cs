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

namespace AlmanacData
{
    public static class AlmanacDataLoader
    {
        private static bool _loaded;
        public static AlmanacData almanacData;
        private static readonly Dictionary<PlantType, PlantInfo> plantDatas = new Dictionary<PlantType, PlantInfo>();
        public static readonly Dictionary<ZombieType, ZombieInfo> zombieDatas = new Dictionary<ZombieType, ZombieInfo>();

        public static PlantInfo GetPlantData(PlantType type)
        {
            if (!_loaded) Reload();
            return plantDatas != null && plantDatas.TryGetValue(type, out var info) ? info : null;
        }
        public static ZombieInfo GetZombieData(ZombieType type)
        {
            if (!_loaded) Reload();
            return zombieDatas != null && zombieDatas.TryGetValue(type, out var info) ? info : null;
        }
        private static AlmanacData ReadCatalog(string resource)
        {
            var asset = Resources.Load<TextAsset>(resource);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text)) return null;
            try
            {
                return JsonUtility.FromJson<AlmanacData>(asset.text);
            }
            catch (ArgumentException error)
            {
                Debug.LogWarning($"Almanac could not read {resource}: {error.Message}");
                return null;
            }
        }
        private static void LoadDetailsData()
        {
            if (almanacData == null) almanacData = new AlmanacData();
            void ReadJson(string resPath)
            {
                var parsed = ReadCatalog(resPath);
                if (parsed?.details != null) almanacData.details.AddRange(parsed.details);
            }
            almanacData.details ??= new List<Details>();
            almanacData.details.Clear();
            ReadJson("DetailStrings");
            ReadJson("Port41Data/DetailStrings_Port41");
        }
        private static void LoadPlantData()
        {
            if (almanacData == null) almanacData = new AlmanacData();
            void ReadJson(string resPath)
            {
                var parsed = ReadCatalog(resPath);
                if (parsed?.plants == null) return;
                foreach (var p in parsed.plants)
                {
                    if (p == null) continue;
                    plantDatas[(PlantType)p.seedType] = p;
                    almanacData.plants.Add(p);
                }
            }
            plantDatas.Clear();
            almanacData.plants ??= new List<PlantInfo>();
            almanacData.plants.Clear();
            ReadJson("LawnStrings");
            ReadJson("Port41Data/LawnStrings_Port41");
        }
        private static void LoadZombieData()
        {
            if (almanacData == null) almanacData = new AlmanacData();
            void ReadJson(string resPath)
            {
                var parsed = ReadCatalog(resPath);
                if (parsed?.zombies == null) return;
                foreach (var z in parsed.zombies)
                {
                    if (z == null) continue;
                    zombieDatas[z.theZombieType] = z;
                    almanacData.zombies.Add(z);
                }
            }
            zombieDatas.Clear();
            almanacData.zombies ??= new List<ZombieInfo>();
            almanacData.zombies.Clear();
            ReadJson("ZombieStrings");
            ReadJson("Port41Data/ZombieStrings_Port41");
        }
        public static void Reload()
        {
            _loaded = false;
            if (almanacData == null) almanacData = new AlmanacData();
            LoadPlantData();
            LoadZombieData();
            LoadDetailsData();
            _loaded = true;
        }
    }
}
