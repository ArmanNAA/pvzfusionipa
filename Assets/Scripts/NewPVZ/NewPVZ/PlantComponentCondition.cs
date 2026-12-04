using System;

namespace NewPVZ
{
    [Serializable]
    public abstract class PlantComponentCondition
    {
        public abstract bool IsMet(PlantEntity plant);
    }
}
