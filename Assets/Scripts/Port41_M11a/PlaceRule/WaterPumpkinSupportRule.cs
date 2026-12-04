using System.Collections.Generic;

namespace PlaceRule
{
    public class WaterPumpkinSupportRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null) return false;
            if (grid.boxType != BoxType.Water) return true;
            return HasSupport(grid.GetPlantsOnLayer(Layer.Lily)) || HasSupport(grid.GetPlantsOnLayer(Layer.Default));
        }

        public static bool HasSupport(IReadOnlyList<Plant> plants)
        {
            if (plants == null) return false;
            for (int i = 0; i < plants.Count; i++)
            {
                Plant p = plants[i];
                if (p == null) continue;
                switch (p.thePlantType)
                {
                    case 12:   // LilyPad
                    case 252:  // CattailGirl
                    case 366:  // Tower_lilyPad
                    case 950:  // SolarLily
                    case 958:  // UltimateCattail
                    case 1067: // CattailPlant
                    case 1068: // IceCattail
                    case 1069: // FireCattail
                    case 1473: // SniperLily
                        return true;
                }
            }
            return false;
        }
    }
}
