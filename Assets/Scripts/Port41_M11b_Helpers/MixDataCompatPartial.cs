using System.Collections.Generic;

public partial class MixData
{
    public sealed partial class MixMatrixAdapter
    {
        public IEnumerable<KeyValuePair<(int, int), int>> AllRecipes() => recipes;
    }

    private static void AddOrderedRecipe(PlantType a, PlantType b, PlantType c)
    {
        data[(int)a, (int)b] = (int)c;
    }

    public static void FirstMix() => InitMixData();
}
