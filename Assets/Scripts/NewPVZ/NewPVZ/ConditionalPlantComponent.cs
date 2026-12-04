using System;
using UnityEngine;

namespace NewPVZ
{
    [Serializable]
    public sealed class ConditionalPlantComponent
    {
        [SerializeReference]
        public PlantComponentCondition condition;
        [SerializeReference]
        public EntityComponent component;
    }
}
