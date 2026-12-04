using System.Collections.Generic;

namespace PlaceRule
{
    public class PresentRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null) return false;
            IReadOnlyList<Plant> plants = grid.GetPlantsOnLayer(Layer.Default);
            bool hasMain = false;
            bool acceptsPresent = false;
            for (int i = 0; i < plants.Count; i++)
            {
                Plant p = plants[i];
                if (p == null) continue;
                if (p.thePlantType == plantType) return false;
                hasMain = true;
                foreach (int basic in CoreEnums.baiscPlants)
                {
                    if (MixData.TryGetMix(p.thePlantType, basic, out _))
                    {
                        acceptsPresent = true;
                        break;
                    }
                }
            }
            if (!hasMain)
            {
                if (grid.boxType == BoxType.Water) return grid.HasPlantOnLayer(Layer.Lily);
                if (grid.boxType == BoxType.Dirt) return grid.HasPlantOnLayer(Layer.Pot);
                return true;
            }
            return acceptsPresent;
        }
    }
}
