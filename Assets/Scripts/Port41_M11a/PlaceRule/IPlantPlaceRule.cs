namespace PlaceRule
{
    public interface IPlantPlaceRule
    {
        bool Check(Board board, BoardGrid grid, int plantType);
    }
}
