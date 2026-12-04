namespace PlaceRule
{
    public class StoneRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            return grid != null && grid.boxType != BoxType.Stone;
        }
    }
}
