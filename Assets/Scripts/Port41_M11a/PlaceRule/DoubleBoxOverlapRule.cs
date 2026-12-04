namespace PlaceRule
{
    public class DoubleBoxOverlapRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null || grid.theColumn <= 0 || board == null)
            {
                return true;
            }
            GridSystem gs = GridSystem.GetOrCreate(board);
            BoardGrid prev = gs != null ? gs.GetGrid(grid.theColumn - 1, grid.theRow) : null;
            return prev == null || !DoubleBoxPlacement.HasPlant(prev);
        }
    }
}
