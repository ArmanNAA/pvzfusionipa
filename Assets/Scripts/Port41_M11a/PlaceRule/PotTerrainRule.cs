namespace PlaceRule
{
    public class PotTerrainRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null) return false;
            return grid.boxType != BoxType.Water && (grid.boxType != BoxType.Dirt
                || TypeMgr.IsNut(plantType) || TypeMgr.IsCaltrop(plantType));
        }
    }
}
