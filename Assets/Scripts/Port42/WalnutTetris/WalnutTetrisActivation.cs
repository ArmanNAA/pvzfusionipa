using UnityEngine;
using PlantType = MixData.PlantType;

namespace WalnutTetris
{
    public sealed class WalnutTetrisActivation
    {
        public PlantType Type { get; }
        public Vector2Int Cell { get; }

        public WalnutTetrisActivation(WalnutTetrisNut nut)
        {
            Type = nut != null ? nut.Type : PlantType.WallNut;
            Cell = nut != null ? nut.Cell : Vector2Int.zero;
        }
    }
}
