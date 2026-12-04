namespace PlaceRule
{
    public class WaterPlantSpaceRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null) return false;
            if (grid.boxType != BoxType.Water || !PlaceManager.IsWaterPlantCompat(plantType)) return true;
            return (!grid.HasPlantOnLayer(Layer.Lily) || PlaceManager.GetLayer(plantType) != Layer.Lily
                    && CreatePlant.ExtraWaterPlantIds.Contains(plantType))
                && !grid.HasPlantOnLayer(Layer.Pumpkin)
                && !grid.HasPlantOnLayer(Layer.Pot);
        }
    }
}
