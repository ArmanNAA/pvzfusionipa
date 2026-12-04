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

namespace GameLevel.RogueShooting
{
    public sealed class ShootingAlmanacDirectory
    {
        private readonly List<PlantType> roots;
        private readonly Dictionary<PlantType, ShootingAlmanacPlant> plants = new Dictionary<PlantType, ShootingAlmanacPlant>();
        private readonly Dictionary<PlantType, IReadOnlyList<List<PlantType>>> routes = new Dictionary<PlantType, IReadOnlyList<List<PlantType>>>();
        private readonly Dictionary<PlantType, string> portraitPaths = new Dictionary<PlantType, string>();
        private readonly Dictionary<ShootingAlmanacCategory, IReadOnlyList<ShootingAlmanacEntry>> categories = new Dictionary<ShootingAlmanacCategory, IReadOnlyList<ShootingAlmanacEntry>>();
        private readonly Dictionary<PlantType, Sprite> portraitCache = new Dictionary<PlantType, Sprite>();

        public IReadOnlyList<PlantType> Roots => roots;

        internal ShootingAlmanacDirectory(List<PlantType> roots, Dictionary<PlantType, ShootingAlmanacPlant> plants, Dictionary<PlantType, IReadOnlyList<List<PlantType>>> routes)
            : this(
                roots,
                plants,
                routes,
                plants?.Values
                    .Where(p => p != null && !string.IsNullOrEmpty(p.PortraitResourcePath))
                    .ToDictionary(p => p.PlantType, p => p.PortraitResourcePath),
                null)
        {
        }
        internal ShootingAlmanacDirectory(List<PlantType> roots, Dictionary<PlantType, ShootingAlmanacPlant> plants, Dictionary<PlantType, IReadOnlyList<List<PlantType>>> routes, Dictionary<PlantType, string> portraitPaths)
            : this(roots, plants, routes, portraitPaths, null)
        {
        }
        internal ShootingAlmanacDirectory(List<PlantType> roots, Dictionary<PlantType, ShootingAlmanacPlant> plants, Dictionary<PlantType, IReadOnlyList<List<PlantType>>> routes, Dictionary<PlantType, string> portraitPaths, Dictionary<ShootingAlmanacCategory, IReadOnlyList<ShootingAlmanacEntry>> categories)
        {
            this.roots = roots != null ? roots.ToList() : new List<PlantType>();
            this.plants = plants != null ? new Dictionary<PlantType, ShootingAlmanacPlant>(plants) : new Dictionary<PlantType, ShootingAlmanacPlant>();
            this.routes = routes != null ? new Dictionary<PlantType, IReadOnlyList<List<PlantType>>>(routes) : new Dictionary<PlantType, IReadOnlyList<List<PlantType>>>();
            this.portraitPaths = portraitPaths != null ? new Dictionary<PlantType, string>(portraitPaths) : new Dictionary<PlantType, string>();
            this.categories = categories != null
                ? categories.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<ShootingAlmanacEntry>)(kv.Value != null ? kv.Value.ToList() : new List<ShootingAlmanacEntry>()))
                : new Dictionary<ShootingAlmanacCategory, IReadOnlyList<ShootingAlmanacEntry>>();
        }
        public IReadOnlyList<ShootingAlmanacEntry> GetEntries(ShootingAlmanacCategory category)
        {
            return categories.TryGetValue(category, out var list) && list != null ? list : Array.Empty<ShootingAlmanacEntry>();
        }
        public ShootingAlmanacPlant GetPlant(PlantType plantType)
        {
            return plants.TryGetValue(plantType, out var plant) ? plant : null;
        }
        public Sprite GetPortrait(PlantType plantType)
        {
            if (portraitCache.TryGetValue(plantType, out var cached) && cached != null)
                return cached;

            Sprite resolved = null;
            if (portraitPaths.TryGetValue(plantType, out var path) && !string.IsNullOrEmpty(path))
                resolved = Resources.Load<Sprite>(path) ?? Resources.Load<Sprite>(path.ToLowerInvariant());

            if (resolved == null && GameAPP.plantPrefab != null && (int)plantType >= 0)
            {
                var prefab = GameAPP.plantPrefab[(int)plantType];
                if (prefab != null)
                {
                    var sr = prefab.GetComponent<SpriteRenderer>();
                    if (sr != null && sr.sprite != null)
                    {
                        resolved = sr.sprite;
                    }
                    else
                    {
                        resolved = prefab.GetComponentsInChildren<SpriteRenderer>(true)
                            .Where(x => x != null && x.sprite != null)
                            .OrderByDescending(x => x.sortingOrder)
                            .Select(x => x.sprite)
                            .FirstOrDefault();
                    }
                }
            }

            if (resolved != null)
                portraitCache[plantType] = resolved;
            return resolved;
        }
                                        public IReadOnlyList<List<PlantType>> GetRoutes(PlantType root)
        {
            if (routes == null || !routes.TryGetValue(root, out var list) || list == null)
                return Array.Empty<List<PlantType>>();
            var copy = new List<List<PlantType>>(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null) copy.Add(new List<PlantType>(list[i]));
            }
            return copy;
        }
    }
}
