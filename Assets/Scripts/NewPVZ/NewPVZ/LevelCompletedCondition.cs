using System;
using NewPVZ.GameLevel;

namespace NewPVZ
{
    [Serializable]
    public sealed class LevelCompletedCondition : PlantComponentCondition
    {
        public Level level;

        public override bool IsMet(PlantEntity plant)
        {
            return GameAPP.levelManager?.Progress != null && GameAPP.levelManager.Progress.IsLevelCompleted(level);
        }
    }
}
