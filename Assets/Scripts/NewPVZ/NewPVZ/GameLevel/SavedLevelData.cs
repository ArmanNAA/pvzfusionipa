using System;
using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    [Serializable]
    public class SavedLevelData
    {
        public Level level;
        public int currentSurvivalRound;
        public int theSun;
        public List<SavedPlantData> plantDatas = new List<SavedPlantData>();

        private static int GetRestoreOrder(SavedPlantData plant)
        {
            if (plant == null) return int.MaxValue;
            return (int)PlantPlacementRules.GetPlaceLayer(plant.thePlantType);
        }

        public void RestoreBoard(Board board)
        {
            if (board == null) return;
            board.theSun = theSun;
            board.RefreshSun();

            if (plantDatas == null || plantDatas.Count == 0)
                return;

            List<SavedPlantData> sorted = new List<SavedPlantData>(plantDatas);
            sorted.Sort((left, right) => GetRestoreOrder(left).CompareTo(GetRestoreOrder(right)));
            for (int i = 0; i < sorted.Count; i++)
                sorted[i]?.CreatePlant(board);
        }
    }
}
