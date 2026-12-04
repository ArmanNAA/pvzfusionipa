using System;
using System.Collections.Generic;
using System.Linq;

namespace NewPVZ
{
    public class Grid
    {
        public int column;
        public int row;
        internal int theColumn { get => column; set => column = value; }
        internal int theRow { get => row; set => row = value; }
        public GridType gridType;
        public List<PlantEntity> plants = new List<PlantEntity>();
        public Board board;
        public bool hasGrave;
        public bool hasCrater;
        public bool hasIce;
        public bool hasVase;

        public bool CanPlace(ZombieType zombieType) => true;

        public bool CanPlace(PlantType plantType)
        {
            return TryResolvePlantPlacement(plantType, out _, out _, null);
        }

        internal bool TryResolvePlantPlacement(PlantType plantType, out PlantType result, out PlantEntity replaced, PlantEntity moving = null)
        {
            result = plantType;
            replaced = null;

            if (!Enum.IsDefined(typeof(PlantType), plantType) || column < 0 || row < 0)
                return false;

            if (board != null)
            {
                if (!board.TryGetGrid(column, row, out Grid current) || current != this)
                    return false;
            }

            PlantEntity fusionTarget = FindFusionTarget(plantType, moving, out PlantType fusionResult);
            if (fusionTarget != null)
            {
                result = fusionResult;
                if (EntityManager.Instance == null || !EntityManager.Instance.HasPlantDefinition(result))
                    return false;
            }

            if (board != null && board.levelData != null)
            {
                int colSpan = result == PlantPlacementRules.CobCannon ? 2 : 1;
                int limit = board.levelData.PlantingColumnLimit.HasValue
                    ? Math.Min(board.levelData.MaxColumn, board.levelData.PlantingColumnLimit.Value)
                    : board.levelData.MaxColumn;
                if (column + colSpan > limit)
                    return false;
            }

            if (!CanPlaceInCell(result, fusionTarget, out PlantEntity repaired, moving))
                return false;

            if (result == PlantPlacementRules.CobCannon && !CanPlaceCobCannon(fusionTarget, moving))
                return false;

            replaced = fusionTarget != null ? fusionTarget : repaired;
            return true;
        }

        private bool CanPlaceCobCannon(PlantEntity ignored, PlantEntity moving)
        {
            if (board == null || board.grids == null) return false;
            int rightCol = column + 1;
            if (rightCol < 0 || row < 0 || rightCol >= board.grids.GetLength(0) || row >= board.grids.GetLength(1))
                return false;

            Grid rightGrid = board.grids[rightCol, row];
            if (rightGrid == null || !rightGrid.CanPlaceInCell(PlantPlacementRules.CobCannon, ignored, out _, moving))
                return false;

            PlantType? leftSupport = GetSupportPlant(ignored, moving)?.thePlantType;
            PlantType? rightSupport = rightGrid.GetSupportPlant(ignored, moving)?.thePlantType;
            return leftSupport == rightSupport;
        }

        private bool CanPlaceInCell(PlantType plantType, PlantEntity ignored, out PlantEntity repaired, PlantEntity moving)
        {
            repaired = null;

            PlantEntity normal = GetNormalPlant(ignored, moving);
            PlantEntity support = GetPlantOnLayer(PlaceLayer.LilyPad, ignored, moving)
                               ?? GetPlantOnLayer(PlaceLayer.Pot, ignored, moving);
            PlantEntity pumpkin = GetPlantOnLayer(PlaceLayer.Pumpkin, ignored, moving);

            if (plantType == PlantPlacementRules.GraveBuster)
                return hasGrave;

            if (plantType == PlantPlacementRules.CoffeeBean)
            {
                PlantEntity fly = GetPlantOnLayer(PlaceLayer.Fly, ignored, moving);
                return fly == null &&
                       normal != null &&
                       PlantPlacementRules.IsMushroom(normal.thePlantType) &&
                       normal.isAsleep &&
                       !normal.isWakingUp &&
                       !normal.isBeingGrabbed;
            }

            if (hasGrave || hasCrater || hasIce || hasVase)
                return false;

            if (gridType != GridType.Grass && gridType != GridType.Water && gridType != GridType.Roof)
                return false;

            if (plantType == PlantPlacementRules.LilyPad ||
                plantType == PlantPlacementRules.TangleKelp ||
                plantType == PlantPlacementRules.SeaShroom ||
                plantType == PlantPlacementRules.Cattail)
            {
                return gridType == GridType.Water && normal == null && support == null;
            }

            bool hasLilyPad = support != null && support.thePlantType == PlantPlacementRules.LilyPad && !support.isBeingGrabbed;
            bool hasPot = support != null && support.thePlantType == PlantPlacementRules.FlowerPot && !support.isBeingGrabbed;

            if ((plantType == PlantPlacementRules.Spikeweed || plantType == PlantPlacementRules.Spikerock) &&
                (gridType != GridType.Grass || support != null))
            {
                return false;
            }

            if (gridType == GridType.Water && !hasLilyPad)
            {
                if (plantType != PlantPlacementRules.Pumpkin || normal == null || normal.thePlantType != PlantPlacementRules.Cattail)
                    return false;
            }

            if (plantType == PlantPlacementRules.FlowerPot)
                return normal == null && support == null && pumpkin == null;

            if (gridType == GridType.Roof && !hasPot)
                return false;

            if (plantType == PlantPlacementRules.Pumpkin)
            {
                if (normal != null && normal.thePlantType == PlantPlacementRules.CobCannon)
                    return false;
                bool allowRepair = ignored == null && moving == null;
                return CanPlaceOrRepair(PlantPlacementRules.Pumpkin, pumpkin, allowRepair, out repaired);
            }

            if (hasLilyPad && plantType == PlantType.PotatoMine)
                return false;

            if (plantType == PlantPlacementRules.CobCannon && pumpkin != null)
                return false;

            bool allowNormalRepair = ignored == null && moving == null;
            return CanPlaceOrRepair(plantType, normal, allowNormalRepair, out repaired);
        }

        private bool CanPlaceOrRepair(PlantType plantType, PlantEntity occupant, bool allowRepair, out PlantEntity repaired)
        {
            repaired = null;
            if (occupant == null) return true;
            if (!allowRepair || !CanRepair(occupant, plantType)) return false;
            repaired = occupant;
            return true;
        }

        private bool CanRepair(PlantEntity plant, PlantType plantType)
        {
            if (board == null || !board.AllowPlantRepair) return false;
            if (plant == null || plant.thePlantType != plantType || plant.isBeingGrabbed) return false;
            if (plantType != PlantType.Wallnut && plantType != PlantPlacementRules.Tallnut && plantType != PlantPlacementRules.Pumpkin)
                return false;

            if (!plant.TryGetEntityComponent(out HealthComponent health) || health.maxHealth <= 0f)
                return false;

            return health.Health < (health.maxHealth * 2f) / 3f;
        }

        private PlantEntity FindFusionTarget(PlantType plantType, PlantEntity moving, out PlantType result)
        {
            result = plantType;
            if (plants == null) return null;

            foreach (PlantEntity existing in plants)
            {
                if (existing == null || existing == moving) continue;
                if (!OccupiesCell(existing) || existing.isBeingGrabbed) continue;
                if (EntityManager.Instance == null) continue;
                if (!EntityManager.Instance.TryGetFusionResult(plantType, existing.thePlantType, out PlantType fused)) continue;
                if (GameAPP.levelManager?.Progress != null && GameAPP.levelManager.Progress.IsRecipeUnlocked(fused))
                {
                    result = fused;
                    return existing;
                }
            }
            return null;
        }

        internal PlantEntity GetNormalPlant(PlantEntity ignored = null, PlantEntity moving = null)
        {
            if (plants == null) return null;
            return plants.FirstOrDefault(p =>
                p != null && p != ignored && p != moving &&
                OccupiesCell(p) &&
                PlantPlacementRules.GetPlaceLayer(p.thePlantType) == PlaceLayer.Land);
        }

        private PlantEntity GetPlantOnLayer(PlaceLayer layer, PlantEntity ignored, PlantEntity moving)
        {
            if (plants == null) return null;
            return plants.FirstOrDefault(p =>
                p != null && p != ignored && p != moving &&
                OccupiesCell(p) &&
                PlantPlacementRules.GetPlaceLayer(p.thePlantType) == layer);
        }

        private PlantEntity GetSupportPlant(PlantEntity ignored, PlantEntity moving)
        {
            return GetPlantOnLayer(PlaceLayer.LilyPad, ignored, moving)
                ?? GetPlantOnLayer(PlaceLayer.Pot, ignored, moving);
        }

        private static bool OccupiesCell(PlantEntity plant)
        {
            return plant != null && !plant.IsDead && !plant.isBeingGrabbed;
        }
    }
}
