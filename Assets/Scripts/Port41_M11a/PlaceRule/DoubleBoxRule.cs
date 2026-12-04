namespace PlaceRule
{
    public class DoubleBoxRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null || board == null)
            {
                return false;
            }
            if (DoubleBoxPlacement.FindMaterials(board, grid.theColumn, grid.theRow, -1, plantType) == null)
            {
                return false;
            }
            GridSystem gs = GridSystem.GetOrCreate(board);
            return gs != null && !gs.HasGrave(grid.theColumn + 1, grid.theRow) && !gs.HasPit(grid.theColumn + 1, grid.theRow);
        }
    }
}
