using System.Collections.Generic;

namespace PlaceRule
{
    public class MixBombRule : IPlantPlaceRule
    {
        public static readonly Dictionary<int, List<int>> MixBombRecipe = new Dictionary<int, List<int>>
        {
            { 14, new List<int> { 1030, 1030, 1161 } },
            { 25, new List<int> { 1098, 1164, 1169 } },
            { 5, new List<int> { 5, 5, 1174 } },
            { 19, new List<int> { 15, 15, 1175 } },
            { 28, new List<int> { 32, 32, 1132 } },
            { 1027, new List<int> { 3, 3, 1266 } },
            { 1070, new List<int> { 6, 6, 1300 } },
            { 26, new List<int> { 26, 26, 1342 } },
            { 990, new List<int> { 990, 990, 977 } },
            { 17, new List<int> { 1060, 1060, 1487 } },
        };

        public bool Check(Board board, BoardGrid grid, int plantType)
        {
            if (grid == null) return false;
            foreach (var kv in grid.PlantsByLayer)
            {
                IReadOnlyList<Plant> list = kv.Value;
                for (int i = 0; i < list.Count; i++)
                {
                    Plant p = list[i];
                    if (p != null && MixBombRecipe.ContainsKey(p.thePlantType))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
