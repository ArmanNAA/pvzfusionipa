namespace PlaceRule
{
    public class PurplePlantRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (plantType == (int)MixData.PlantType.TallNut)
                return true;
            if (Mouse.Instance == null)
                return true;
            if (Mouse.Instance.thePlantOnGlove != null)
                return true;
            if (Mouse.Instance.theCardOnMouse is DroppedCard dropped && dropped.AllowsSpecialSeed)
                return true;
            return Mouse.Instance.theCardOnMouse == null;
        }
    }
}
