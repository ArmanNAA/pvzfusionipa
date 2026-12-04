using System;
using UnityEngine;

namespace NewPVZ
{
    [Serializable]
    public sealed class PlantAttributeInterval
    {
        public string name;
        [Min(0f)]
        public float seconds;
    }
}
