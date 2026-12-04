namespace PlaceRule
{
    public class PuffTerrainRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null) return false;
            if (grid.boxType == BoxType.Dirt && !TypeMgr.IsNut(plantType) && !TypeMgr.IsCaltrop(plantType))
                return false;
            if (grid.boxType != BoxType.Water) return true;
            return grid.HasPlantOnLayer(Layer.Lily);
        }
    }
}
