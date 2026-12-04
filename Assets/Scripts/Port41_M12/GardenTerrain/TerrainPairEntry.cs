using System;
using UnityEngine.Tilemaps;

namespace GardenTerrain
{
    [Serializable]
    public struct TerrainPairEntry
    {
        public int highIndex;
        public int lowIndex;
        public TileBase[] tiles;
    }
}
