using System;
using UnityEngine;

namespace NewPVZ
{
    internal sealed class BoardPlantingBoundary : IDisposable
    {
        private GameObject view;

        internal BoardPlantingBoundary(Board board)
        {
            if (board == null || board.levelData == null || !board.levelData.MaxPlantColumn.HasValue || GridManager.Instance == null)
                return;

            int maxCol = board.levelData.MaxPlantColumn.Value - 1;
            int rows = board.RowNum;
            if (maxCol < 0 || rows <= 0) return;

            Sprite sprite = Resources.Load<Sprite>("image/Wallnut_bowlingstripe");
            if (sprite == null)
            {
                Debug.LogError("[NewPVZ] Missing Image/Wallnut_bowlingstripe");
                return;
            }

            Bounds top = GridManager.Instance.GetBoundsFromGrid(maxCol, 0);
            Bounds bottom = GridManager.Instance.GetBoundsFromGrid(maxCol, rows - 1);
            float lineX = GridManager.Instance.GetXFromColumn(maxCol) + top.extents.x;
            float minY = Mathf.Min(top.min.y, bottom.min.y);
            float maxY = Mathf.Max(top.max.y, bottom.max.y);
            float height = Mathf.Max(0.1f, maxY - minY);

            view = new GameObject("PlantingBoundary");
            view.hideFlags = HideFlags.DontSave;
            view.layer = board.gameObject.layer;
            view.transform.SetParent(board.transform, false);
            view.transform.position = new Vector3(lineX, (minY + maxY) * 0.5f, 0f);

            SpriteRenderer sr = view.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;
            float spriteH = Mathf.Max(0.01f, sprite.bounds.size.y);
            view.transform.localScale = new Vector3(1f, height / spriteH, 1f);
        }

        public void Dispose()
        {
            if (view != null)
            {
                view.SetActive(false);
                UnityEngine.Object.Destroy(view);
                view = null;
            }
        }
    }
}
