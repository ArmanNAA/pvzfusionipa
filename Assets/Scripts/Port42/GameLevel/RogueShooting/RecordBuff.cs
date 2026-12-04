using System;
using UI;

namespace GameLevel.RogueShooting
{
    [Serializable]
    public class RecordBuff
    {
        public int wave;
        public int order;
        public string name;
        public Quality quality;
        public float amount;
    }
}
