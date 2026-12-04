using System.Collections.Generic;

namespace PlaceRule
{
    public class BigPumpkinRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null)
            {
                return false;
            }
            if (DoubleBoxPlacement.HasPlant(grid))
            {
                return false;
            }
            IReadOnlyList<Plant> pumpkins = grid.GetPlantsOnLayer(Layer.Pumpkin);
            for (int i = 0; i < pumpkins.Count; i++)
            {
                Plant p = pumpkins[i];
                if (p != null && p.thePlantType == 1169) // BigPumpkin
                {
                    return false;
                }
            }
            return true;
        }
    }
}
