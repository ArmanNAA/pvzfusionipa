using System.Collections.Generic;

namespace PlaceRule
{
    public class PuffCountRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null) return false;
            IReadOnlyList<Plant> plants = grid.GetPlantsOnLayer(Layer.Default);
            int puffCount = 0;
            for (int i = 0; i < plants.Count; i++)
            {
                Plant p = plants[i];
                if (p == null) continue;
                if (PlaceManager.IsPuffCompat(p.thePlantType))
                {
                    puffCount++;
                }
                else
                {
                    return false;
                }
            }
            return puffCount < 3;
        }
    }
}
