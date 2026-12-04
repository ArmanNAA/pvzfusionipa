using System;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    [Serializable]
    public class RecordUpgrade
    {
        public int wave;
        public int order;
        public PlantType sorceType;
        public PlantType targetType;
    }
}
