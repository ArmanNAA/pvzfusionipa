using System;
using UnityEngine.Tilemaps;

namespace GardenTerrain
{
    [Serializable]
    public struct TerrainMaterialEntry
    {
        public string displayName;
        public TileBase logicTile;
        public TileBase pureTile;
    }
}
