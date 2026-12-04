using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace GardenTerrain
{
    /// <summary>Maintains a render tile for each four-corner neighborhood on a logical Tilemap.</summary>
    public abstract class DualGridTilemap : MonoBehaviour
    {
        public Tilemap logicMap;
        public Tilemap renderMap;

        protected static readonly Vector3Int[] Corners =
        {
            Vector3Int.zero, Vector3Int.right, Vector3Int.up, Vector3Int.right + Vector3Int.up
        };

        private readonly HashSet<Vector3Int> dirtyCells = new HashSet<Vector3Int>();
        private Grid appliedGrid;
        private Vector3 appliedSize;
        private Vector3 appliedGap;

        protected virtual bool IsConfigured => logicMap != null && renderMap != null && logicMap != renderMap;

        protected virtual void OnEnable()
        {
            Tilemap.tilemapPositionsChanged += OnLogicTilesChanged;
            UpdateCellLayout(true);
            RefreshAll();
        }

        protected virtual void OnDisable()
        {
            Tilemap.tilemapPositionsChanged -= OnLogicTilesChanged;
            dirtyCells.Clear();
        }

        private void OnLogicTilesChanged(Tilemap map, NativeArray<Vector3Int> positions)
        {
            if (map != logicMap || !IsConfigured) return;
            for (int i = 0; i < positions.Length; i++)
                AddNeighbors(positions[i]);
        }

        protected virtual void LateUpdate()
        {
            UpdateCellLayout(false);
            FlushChanges();
        }

        protected void UpdateCellLayout(bool refresh)
        {
            if (!IsConfigured) return;
            Grid grid = logicMap.layoutGrid;
            if (grid == null || renderMap.layoutGrid != grid) return;
            Vector3 size = grid.cellSize;
            Vector3 gap = grid.cellGap;
            Vector3 stride = size + gap;
            Vector3 position = logicMap.transform.localPosition + new Vector3(stride.x * 0.5f, stride.y * 0.5f, 0f);
            if (renderMap.transform.localPosition != position)
                renderMap.transform.localPosition = position;
            if (!refresh && appliedGrid == grid && appliedSize == size && appliedGap == gap) return;
            appliedGrid = grid;
            appliedSize = size;
            appliedGap = gap;
            renderMap.RefreshAllTiles();
        }

        /// <summary>
        /// Updates the logical tile and its four rendered neighbors immediately. External Tilemap
        /// edits are batched and reflected before rendering on the next LateUpdate.
        /// </summary>
        public bool SetLogicalTile(Vector3Int position, TileBase tile)
        {
            if (!IsConfigured) return false;
            logicMap.SetTile(position, tile);
            AddNeighbors(position);
            FlushChanges();
            return true;
        }

        public void RefreshAll()
        {
            dirtyCells.Clear();
            if (!IsConfigured) return;

            // This component owns the render map. Clear previous positions even when the source shrinks.
            renderMap.ClearAllTiles();
            foreach (Vector3Int position in logicMap.cellBounds.allPositionsWithin)
            {
                if (logicMap.HasTile(position))
                    AddNeighbors(position);
            }
            FlushChanges();
        }

        public void RefreshRenderCell(Vector3Int position)
        {
            if (IsConfigured)
                renderMap.SetTile(position, SelectTile(position));
        }

        private void AddNeighbors(Vector3Int position)
        {
            foreach (Vector3Int offset in Corners)
                dirtyCells.Add(position - offset);
        }

        private void FlushChanges()
        {
            if (!IsConfigured || dirtyCells.Count == 0) return;
            foreach (Vector3Int position in dirtyCells)
                RefreshRenderCell(position);
            dirtyCells.Clear();
        }

        protected abstract TileBase SelectTile(Vector3Int position);
    }
}
