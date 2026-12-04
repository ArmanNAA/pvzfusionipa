using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace PlaceRule
{
    public static class PlaceManager
    {
        private static readonly IPlantPlaceRule iceRoadRule = new IceRoadRule();
        private static readonly IPlantPlaceRule puffLevelRule = new PuffLevelRule();
        private static readonly IPlantPlaceRule stoneRule = new StoneRule();
        private static readonly IPlantPlaceRule gridItemRule = new GridItemRule();
        private static readonly IPlantPlaceRule doubleBoxOverlapRule = new DoubleBoxOverlapRule();
        private static readonly IPlantPlaceRule bigPumpkinRule = new BigPumpkinRule();
        private static readonly IPlantPlaceRule potTerrainRule = new PotTerrainRule();
        private static readonly IPlantPlaceRule roofRule = new RoofRule();
        private static readonly IPlantPlaceRule presentRule = new PresentRule();
        private static readonly IPlantPlaceRule mixBombRule = new MixBombRule();
        private static readonly IPlantPlaceRule purplePlantRule = new PurplePlantRule();
        private static readonly IPlantPlaceRule doubleBoxRule = new DoubleBoxRule();
        private static readonly IPlantPlaceRule pumpkinSpaceRule = new PumpkinSpaceRule();
        private static readonly IPlantPlaceRule waterPumpkinSupportRule = new WaterPumpkinSupportRule();
        private static readonly IPlantPlaceRule puffTerrainRule = new PuffTerrainRule();
        private static readonly IPlantPlaceRule puffCountRule = new PuffCountRule();
        private static readonly IPlantPlaceRule ordinaryTerrainRule = new OrdinaryTerrainRule();
        private static readonly IPlantPlaceRule waterPlantSpaceRule = new WaterPlantSpaceRule();
        private static readonly IPlantPlaceRule lilySupportRule = new LilySupportRule();
        private static readonly IPlantPlaceRule emptyDefaultRule = new EmptyLayerRule(Layer.Default);
        private static readonly IPlantPlaceRule emptyPotRule = new EmptyLayerRule(Layer.Pot);
        private static readonly IPlantPlaceRule emptyPumpkinRule = new EmptyLayerRule(Layer.Pumpkin);
        private static readonly IPlantPlaceRule emptyFlyRule = new EmptyLayerRule(Layer.Fly);

        private static readonly Dictionary<int, IReadOnlyList<IPlantPlaceRule>> rulesByPlant =
            new Dictionary<int, IReadOnlyList<IPlantPlaceRule>>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            rulesByPlant.Clear();
        }

        public static Layer GetLayer(int thePlantType)
        {
            if (TypeConfiguration.TryGetPlantAsset(thePlantType, out var asset)) return asset.Layer;
            var prefab = GameAPP.plantPrefab[thePlantType];
            return prefab != null && prefab.TryGetComponent(out Plant plant) ? GetLayer(plant) : Layer.Default;
        }

        internal static Layer GetLayer(Plant plant)
        {
            if (plant.isFly) return Layer.Fly;
            if (plant.isPot) return Layer.Pot;
            if (plant.isPumpkin) return Layer.Pumpkin;
            if (plant.isLily) return Layer.Lily;
            return TypeConfiguration.GetLayer(plant.thePlantType);
        }

        public static bool CanPlace(int theColumn, int theRow, int thePlantType)
            => CanPlace(Board.Instance, theColumn, theRow, thePlantType);

        public static bool CanPlace(int theColumn, int theRow, PlantType thePlantType)
            => CanPlace(theColumn, theRow, (int)thePlantType);

        internal static bool CanPlace(Board board, int theColumn, int theRow, int thePlantType, bool allowSpecialSeed = false)
        {
            if (board == null || theRow < 0 || theRow >= board.roadNum) return false;
            GridSystem gs = board.EnsureGridSystem();
            BoardGrid grid = gs.GetGrid(theColumn, theRow);
            if (grid == null) return false;
            Layer layer = GetLayer(thePlantType);
            if (layer != Layer.Fly && board.IsPlantingBlocked(theColumn, theRow, thePlantType)) return false;
            if (grid.boxType == BoxType.Water && OrdinaryTerrainRule.IsHardLand(thePlantType)) return false;
            if (TypeConfiguration.HasPlantCategory(thePlantType, PlantCategory.DoubleBoxPlants)
                && gs.GetBoxType(theColumn + 1, theRow) == BoxType.Water
                && OrdinaryTerrainRule.IsHardLand(thePlantType)) return false;
            if ((board.isTowerDefense || board.boardTag.isTowerDefence)
                && grid.boxType == BoxType.Dirt_water
                && layer != Layer.Fly
                && !OrdinaryTerrainRule.CanPlantOnRoad(thePlantType)
                && !TypeMgr.IsPotatoMine(thePlantType)) return false;
            IReadOnlyList<IPlantPlaceRule> rules = GetRules(thePlantType);
            for (int i = 0; i < rules.Count; i++)
            {
                if (allowSpecialSeed && rules[i] is PurplePlantRule)
                    continue;
                if (!rules[i].Check(board, grid, thePlantType))
                {
                    return false;
                }
            }
            return true;
        }

        public static IReadOnlyList<IPlantPlaceRule> GetRules(int plantType)
        {
            if (rulesByPlant.TryGetValue(plantType, out IReadOnlyList<IPlantPlaceRule> cached))
            {
                return cached;
            }
            IReadOnlyList<IPlantPlaceRule> created = CreateRules(plantType).AsReadOnly();
            rulesByPlant[plantType] = created;
            return created;
        }

        private static List<IPlantPlaceRule> CreateRules(int plantType)
        {
            var list = new List<IPlantPlaceRule>
            {
                iceRoadRule,
                puffLevelRule,
            };

            Layer layer = GetLayer(plantType);
            if (layer == Layer.Fly)
            {
                list.Add(emptyFlyRule);
                return list;
            }

            list.Add(stoneRule);
            list.Add(gridItemRule);
            list.Add(doubleBoxOverlapRule);

            if (plantType == 1169) // BigPumpkin
            {
                list.Add(bigPumpkinRule);
                return list;
            }
            if (plantType == 221) // MixAnim
            {
                return list;
            }
            if (layer == Layer.Pot)
            {
                list.Add(potTerrainRule);
                list.Add(emptyPotRule);
                return list;
            }

            list.Add(roofRule);

            if (plantType == 244) // MixBomb
            {
                list.Add(mixBombRule);
                return list;
            }
            if (plantType == 245) // Imitater
            {
                return list;
            }
            if (plantType == 256) // Present
            {
                list.Add(presentRule);
                return list;
            }

            if (TypeConfiguration.GetPlants(PlantCategory.PurplePlants).Contains(plantType))
            {
                list.Add(purplePlantRule);
            }

            if (TypeConfiguration.GetPlants(PlantCategory.DoubleBoxPlants).Contains(plantType))
            {
                list.Add(doubleBoxRule);
                return list;
            }

            if (layer == Layer.Pumpkin)
            {
                list.Add(emptyPumpkinRule);
                list.Add(pumpkinSpaceRule);
                list.Add(waterPumpkinSupportRule);
                return list;
            }

            if (IsPuffCompat(plantType))
            {
                list.Add(puffTerrainRule);
                list.Add(puffCountRule);
                return list;
            }

            list.Add(ordinaryTerrainRule);
            list.Add(waterPlantSpaceRule);
            list.Add(lilySupportRule);
            list.Add(emptyDefaultRule);
            return list;
        }

        internal static bool IsWaterPlantCompat(int plantType)
            => TypeMgr.IsWaterPlant(plantType) || CreatePlant.ExtraWaterPlantIds.Contains(plantType);

        internal static bool IsPuffCompat(int plantType)
            => TypeMgr.IsPuff(plantType);

        internal static bool TryGetMix(int left, int right, out int result, bool ordered)
            => MixData.TryGetMix(left, right, out result, ordered);
    }
}
