namespace PlaceRule
{
    public class LilySupportRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null) return false;
            if (grid.boxType != BoxType.Water || PlaceManager.IsWaterPlantCompat(plantType)) return true;
            return grid.HasPlantOnLayer(Layer.Lily);
        }
    }
}
