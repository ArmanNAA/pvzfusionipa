namespace PlaceRule
{
    public class EmptyLayerRule : IPlantPlaceRule
    {
        private readonly Layer layer;

        public EmptyLayerRule(Layer layer)
        {
            this.layer = layer;
        }

        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null) return false;
            if (layer == Layer.Default && plantType == (int)MixData.PlantType.DoomShroom)
            {
                foreach (var plant in grid.GetPlantsOnLayer(layer))
                    if (plant != null && plant.thePlantType != (int)MixData.PlantType.DoomCaltrop)
                        return false;
                return true;
            }
            return !grid.HasPlantOnLayer(layer);
        }
    }
}
