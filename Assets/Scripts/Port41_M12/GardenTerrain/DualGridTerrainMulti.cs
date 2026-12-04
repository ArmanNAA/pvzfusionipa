using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace GardenTerrain
{
    public class DualGridTerrainMulti : DualGridTilemap
    {
        public TileBase waterLogicTile;
        public List<TerrainMaterialEntry> materials = new List<TerrainMaterialEntry>();
        public List<TerrainPairEntry> pairs = new List<TerrainPairEntry>();
        [SerializeField] private int missingMaterialIndex = 2;

        protected override bool IsConfigured => base.IsConfigured && materials != null && materials.Count > 0;

        protected override TileBase SelectTile(Vector3Int position)
        {
            TileBase lowerLeft = logicMap.GetTile(position);
            TileBase lowerRight = logicMap.GetTile(position + Vector3Int.right);
            TileBase upperLeft = logicMap.GetTile(position + Vector3Int.up);
            TileBase upperRight = logicMap.GetTile(position + Vector3Int.right + Vector3Int.up);

            if (lowerLeft == null && lowerRight == null && upperLeft == null && upperRight == null)
                return null;

            int m0 = MaterialOf(lowerLeft);
            int m1 = MaterialOf(lowerRight);
            int m2 = MaterialOf(upperLeft);
            int m3 = MaterialOf(upperRight);
            int high = Mathf.Min(Mathf.Min(m0, m1), Mathf.Min(m2, m3));
            int highMask = (m0 == high ? 1 : 0) | (m1 == high ? 2 : 0)
                | (m2 == high ? 4 : 0) | (m3 == high ? 8 : 0);
            int low = Mathf.Min(Mathf.Min(m0 == high ? int.MaxValue : m0, m1 == high ? int.MaxValue : m1),
                Mathf.Min(m2 == high ? int.MaxValue : m2, m3 == high ? int.MaxValue : m3));

            if (low < materials.Count && pairs != null)
            {
                // The staged tables use the lower-numbered material as the high-priority cover.
                foreach (TerrainPairEntry pair in pairs)
                {
                    if (pair.highIndex != high || pair.lowIndex != low || pair.tiles == null) continue;
                    if (highMask < pair.tiles.Length && pair.tiles[highMask] != null)
                        return pair.tiles[highMask];
                }
            }
            if (high < materials.Count)
                return materials[high].pureTile != null ? materials[high].pureTile : materials[high].logicTile;
            return lowerLeft ?? lowerRight ?? upperLeft ?? upperRight;
        }
    
        public void Flush()
        {
            if (!isActiveAndEnabled || !IsConfigured) return;
            base.LateUpdate();
            renderMap.CompressBounds();
            renderMap.RefreshAllTiles();
        }

        public void Rebuild()
        {
            if (!isActiveAndEnabled || !IsConfigured) return;
            RefreshCellLayout();
            RefreshAll();
            renderMap.CompressBounds();
        }

        public void RefreshCellLayout() => UpdateCellLayout(true);

        public void SetCellSize(float width, float height)
        {
            if (width <= 0f) throw new System.ArgumentOutOfRangeException(nameof(width));
            if (height <= 0f) throw new System.ArgumentOutOfRangeException(nameof(height));
            if (logicMap != null && logicMap.layoutGrid != null)
            {
                logicMap.layoutGrid.cellSize = new Vector3(width, height, logicMap.layoutGrid.cellSize.z);
                RefreshCellLayout();
            }
        }

        private int MaterialOf(TileBase tile)
        {
            if (tile != null)
            {
                for (int i = 0; i < materials.Count; i++)
                    if (materials[i].logicTile == tile || materials[i].pureTile == tile)
                        return i;
            }
            return missingMaterialIndex >= 0 && missingMaterialIndex < materials.Count
                ? missingMaterialIndex : int.MaxValue;
        }
    }
}
