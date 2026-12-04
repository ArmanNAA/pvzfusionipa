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
    public sealed class ShootingAlmanacUnlocks
    {
        public const int PlantCost = 100;
        public const int RouteCost = 50;
        public const int TacticMaxCost = 300;
        private const int CurrentVersion = 2;
        private static readonly PlantType[][] StartingRoutes = new PlantType[][]
        {
            new[] { PlantType.Peashooter, PlantType.CherryGatling, PlantType.UltimateGatling },
            new[] { PlantType.WallNut, PlantType.SuperChomper, PlantType.UltimateChomper },
            new[] { PlantType.FumeShroom, PlantType.IceFumeShroom, PlantType.UltimateFume },
            new[] { PlantType.Cactus, PlantType.DoomCactus, PlantType.UltimateCactus },
            new[] { PlantType.StarFruit, PlantType.SuperStar, PlantType.UltimateStar },
        };
        private readonly RogueShootingData data;
        private readonly ShootingAlmanacDirectory catalog;
        private readonly Dictionary<PlantType, IReadOnlyList<List<PlantType>>> upgradeRoutes = new Dictionary<PlantType, IReadOnlyList<List<PlantType>>>();
        private readonly HashSet<string> tacticMaxEntries = new HashSet<string>();
        private readonly Action persist;
        private bool purchasing;

        public int Coins => data != null ? Math.Max(0, data.godCoins) : 0;

        public ShootingAlmanacUnlocks(RogueShootingData data, ShootingAlmanacDirectory catalog, Action persist)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.catalog = catalog;
            this.persist = persist;

            if (this.data.unlockedPlants == null) this.data.unlockedPlants = new List<PlantType>();
            if (this.data.unlockedRoutes == null) this.data.unlockedRoutes = new List<string>();
            if (this.data.unlockedTacticMaxEntries == null) this.data.unlockedTacticMaxEntries = new List<string>();

            if (this.catalog != null)
            {
                if (this.catalog.Roots != null)
                {
                    foreach (var root in this.catalog.Roots)
                        upgradeRoutes[root] = this.catalog.GetRoutes(root);
                }

                var tactics = this.catalog.GetEntries(ShootingAlmanacCategory.Tactics);
                if (tactics != null)
                {
                    foreach (var entry in tactics)
                    {
                        if (entry != null && entry.Tier == 4 && !string.IsNullOrEmpty(entry.Id))
                            tacticMaxEntries.Add(entry.Id);
                    }
                }
            }

            if (this.data.unlockVersion < CurrentVersion)
            {
                foreach (var route in StartingRoutes)
                {
                    if (route == null || route.Length == 0) continue;
                    var root = route[0];
                    if (!this.data.unlockedPlants.Contains(root))
                        this.data.unlockedPlants.Add(root);
                    var rid = RouteId(route);
                    if (!this.data.unlockedRoutes.Contains(rid))
                        this.data.unlockedRoutes.Add(rid);
                }
                this.data.unlockVersion = CurrentVersion;
            }
        }
        private static bool Fail(string message, out string error)
        {
            error = message ?? string.Empty;
            return false;
        }
        public IReadOnlyList<PlantType> GetFirstRoute(PlantType plantType)
        {
            if (catalog == null || !catalog.Roots.Contains(plantType))
                return Array.Empty<PlantType>();
            var list = catalog.GetRoutes(plantType);
            return list != null && list.Count > 0 ? list[0] : Array.Empty<PlantType>();
        }
        private bool IsExpertPlant(PlantType plantType)
        {
            if (catalog == null) return false;
            var entries = catalog.GetEntries(ShootingAlmanacCategory.Expert);
            return entries != null && entries.Any(e => e != null && e.RelatedPlantType == plantType);
        }
        private bool IsKnownRoute(IReadOnlyList<PlantType> route)
        {
            if (route == null || route.Count == 0 || catalog == null) return false;
            var root = route[0];
            if (!catalog.Roots.Contains(root)) return false;
            var rootRoutes = catalog.GetRoutes(root);
            return rootRoutes != null && rootRoutes.Any(r => r != null && r.SequenceEqual(route));
        }
        public bool IsPlantUnlocked(PlantType plantType)
        {
            if (IsExpertPlant(plantType)) return true;
            if (IsRootUnlocked(plantType)) return true;
            if (data != null && data.unlockedPlants != null && data.unlockedPlants.Contains(plantType)) return true;
            if (catalog != null)
            {
                foreach (var root in catalog.Roots)
                {
                    if (!IsRootUnlocked(root)) continue;
                    var rootRoutes = catalog.GetRoutes(root);
                    if (rootRoutes == null) continue;
                    foreach (var route in rootRoutes)
                    {
                        if (route != null && route.Contains(plantType) && IsRouteUnlocked(route))
                            return true;
                    }
                }
            }
            return false;
        }
        private bool IsPurchasablePlant(PlantType plantType)
        {
            if (catalog == null || plantType == PlantType.Nothing) return false;
            return catalog.GetPlant(plantType) != null && catalog.Roots.Contains(plantType);
        }
        public bool IsRootUnlocked(PlantType plantType)
        {
            if (data == null || data.unlockedPlants == null) return false;
            if (!data.unlockedPlants.Contains(plantType)) return false;
            return catalog == null || catalog.Roots.Contains(plantType);
        }
        public bool IsRouteUnlocked(IReadOnlyList<PlantType> route)
        {
            if (route == null || route.Count == 0) return false;
            if (StartingRoutes.Any(sr => sr != null && sr.SequenceEqual(route))) return true;
            if (data == null || data.unlockedRoutes == null) return false;
            return data.unlockedRoutes.Contains(RouteId(route));
        }
        public bool IsTacticMaxUnlocked(string entryId)
        {
            if (string.IsNullOrEmpty(entryId) || data == null || data.unlockedTacticMaxEntries == null)
                return false;
            return data.unlockedTacticMaxEntries.Contains(entryId);
        }
        public bool IsUpgradeUnlocked(PlantType from, PlantType to)
        {
            if (catalog == null) return false;
            foreach (var root in catalog.Roots)
            {
                if (!IsRootUnlocked(root)) continue;
                var rootRoutes = catalog.GetRoutes(root);
                if (rootRoutes == null) continue;
                foreach (var route in rootRoutes)
                {
                    if (route == null || !IsRouteUnlocked(route)) continue;
                    for (int i = 0; i + 1 < route.Count; i++)
                    {
                        if (route[i] == from && route[i + 1] == to)
                            return true;
                    }
                }
            }
            return false;
        }
        private bool Purchase(int price, Action unlock, out string error)
        {
            if (purchasing) return Fail("正在保存本次解锁，请稍后再试。", out error);
            if (data == null || Coins < price) return Fail(string.Format("诸神币不足，需要 {0} 诸神币。", price), out error);

            int prevCoins = data.godCoins;
            bool prevHintPurchased = data.hasPurchasedAlmanacUnlock;
            var prevPlants = data.unlockedPlants.ToList();
            var prevRoutes = data.unlockedRoutes.ToList();
            var prevTactics = data.unlockedTacticMaxEntries.ToList();

            purchasing = true;
            try
            {
                data.godCoins = prevCoins - price;
                data.hasPurchasedAlmanacUnlock = true;
                unlock?.Invoke();
                persist?.Invoke();
                error = string.Empty;
                return true;
            }
            catch
            {
                data.godCoins = prevCoins;
                data.hasPurchasedAlmanacUnlock = prevHintPurchased;
                data.unlockedPlants.Clear();
                data.unlockedPlants.AddRange(prevPlants);
                data.unlockedRoutes.Clear();
                data.unlockedRoutes.AddRange(prevRoutes);
                data.unlockedTacticMaxEntries.Clear();
                data.unlockedTacticMaxEntries.AddRange(prevTactics);
                return Fail("当前无法保存解锁，请稍后重试。", out error);
            }
            finally
            {
                purchasing = false;
            }
        }
        private static string RouteId(IEnumerable<PlantType> route)
        {
            return route != null ? string.Join(">", route.Select(p => p.ToString())) : string.Empty;
        }
        public bool TryBuyPlant(PlantType plantType, out string error)
        {
            if (IsExpertPlant(plantType)) return Fail("专家植物可直接使用，无需购买。", out error);
            if (!IsPurchasablePlant(plantType)) return Fail("该植物不在可解锁目录中。", out error);
            if (IsRootUnlocked(plantType)) return Fail("该植物已经解锁。", out error);
            var firstRoute = GetFirstRoute(plantType);
            return Purchase(PlantCost, () =>
            {
                if (!data.unlockedPlants.Contains(plantType))
                    data.unlockedPlants.Add(plantType);
                if (firstRoute != null && firstRoute.Count > 0)
                {
                    var rid = RouteId(firstRoute);
                    if (!string.IsNullOrEmpty(rid) && !data.unlockedRoutes.Contains(rid))
                        data.unlockedRoutes.Add(rid);
                }
            }, out error);
        }
        public bool TryBuyRoute(IReadOnlyList<PlantType> route, out string error)
        {
            if (!IsKnownRoute(route)) return Fail("该升级路线不在可解锁目录中。", out error);
            if (!IsRootUnlocked(route[0])) return Fail("请先解锁这条路线的基础植物。", out error);
            if (IsRouteUnlocked(route)) return Fail("该升级路线已经解锁。", out error);
            var rid = RouteId(route);
            return Purchase(RouteCost, () =>
            {
                if (!data.unlockedRoutes.Contains(rid))
                    data.unlockedRoutes.Add(rid);
            }, out error);
        }
        public bool TryBuyTacticMax(string entryId, out string error)
        {
            if (string.IsNullOrEmpty(entryId) || !tacticMaxEntries.Contains(entryId))
                return Fail("仅战术满阶词条需要购买，1至3级可直接使用。", out error);
            if (IsTacticMaxUnlocked(entryId))
                return Fail("该战术满阶已经解锁。", out error);
            return Purchase(TacticMaxCost, () =>
            {
                if (!data.unlockedTacticMaxEntries.Contains(entryId))
                    data.unlockedTacticMaxEntries.Add(entryId);
            }, out error);
        }
    }
}
