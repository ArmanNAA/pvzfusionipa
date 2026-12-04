namespace PlaceRule
{
    public class PumpkinSpaceRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            return grid != null && !DoubleBoxPlacement.HasPlant(grid);
        }
    }
}
