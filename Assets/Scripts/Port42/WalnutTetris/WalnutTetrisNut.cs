using UnityEngine;
using PlantType = MixData.PlantType;

namespace WalnutTetris
{
    public sealed class WalnutTetrisNut
    {
        public int Id { get; }
        public PlantType Type { get; }
        public Vector2Int Cell { get; set; }
        public float FrozenTime { get; set; }

        public bool IsFrozen => FrozenTime > 0f;

        public WalnutTetrisNut(int id, PlantType type, Vector2Int cell)
        {
            Id = id;
            Type = type;
            Cell = cell;
        }
    }
}
