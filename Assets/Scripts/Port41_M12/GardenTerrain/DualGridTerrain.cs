using UnityEngine;
using UnityEngine.Tilemaps;

namespace GardenTerrain
{
    public class DualGridTerrain : DualGridTilemap
    {
        public TileBase grass;
        public TileBase soil;
        public DualGridRenderTile[] renderTiles;

        protected override bool IsConfigured => base.IsConfigured && grass != null
            && renderTiles != null && renderTiles.Length >= 16;

        protected override TileBase SelectTile(Vector3Int position)
        {
            int mask = 0;
            bool hasSourceTile = false;
            for (int i = 0; i < Corners.Length; i++)
            {
                TileBase tile = logicMap.GetTile(position + Corners[i]);
                if (tile == null) continue;

                hasSourceTile = true;
                if (tile == grass)
                    mask |= 1 << i;
            }

            if (!hasSourceTile) return null;
            return renderTiles[mask] != null ? renderTiles[mask] : mask != 0 ? grass : soil;
        }
    
        public void Flush()
        {
            if (!isActiveAndEnabled || !IsConfigured) return;
            base.LateUpdate();
            renderMap.CompressBounds();
            renderMap.RefreshAllTiles();
        }

        public int GetMask(Vector3Int renderCell)
        {
            int mask = 0;
            if (logicMap == null || grass == null) return mask;
            for (int i = 0; i < Corners.Length; i++)
                if (logicMap.GetTile(renderCell + Corners[i]) == grass) mask |= 1 << i;
            return mask;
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

        public void SetTerrain(Vector3Int cell, bool isGrass)
        {
            SetLogicalTile(cell, isGrass ? grass : soil);
        }
}
}
