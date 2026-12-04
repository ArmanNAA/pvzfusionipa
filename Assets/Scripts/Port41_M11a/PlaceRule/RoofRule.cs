namespace PlaceRule
{
    public class RoofRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null) return false;
            if (grid.boxType != BoxType.Roof) return true;
            if (TypeMgr.IsCaltrop(plantType) || PlaceManager.IsWaterPlantCompat(plantType))
            {
                return false;
            }
            return grid.HasPlantOnLayer(Layer.Pot);
        }
    }
}
