namespace PlaceRule
{
    public class PuffLevelRule : IPlantPlaceRule
    {
        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (GameAPP.theBoardType == 1 && (GameAPP.theBoardLevel == 29 || GameAPP.theBoardLevel == 82))
            {
                return PlaceManager.IsPuffCompat(plantType);
            }
            return true;
        }
    }
}
