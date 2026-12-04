using UnityEngine;

namespace WalnutTetris
{
    public sealed class WalnutTetrisBorder : MonoBehaviour
    {
        private Sprite tiledSprite;

        public void Initialize(WalnutTetrisController controller)
        {
            if (controller == null) return;
            const string stripePath = "image/Wallnut_bowlingstripe";
            Sprite source = Resources.Load<Sprite>(stripePath);
            Texture2D texture = source != null && !source.packed ? source.texture : Resources.Load<Texture2D>(stripePath);
            if (texture != null)
            {
                Rect rect = source != null && !source.packed ? source.textureRect : new Rect(0f, 0f, texture.width, texture.height);
                float pixelsPerUnit = source != null ? source.pixelsPerUnit : 100f;
                tiledSprite = Sprite.Create(texture, rect, Vector2.one * 0.5f, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }

            Vector2 cell = controller.CellSize;
            float w = cell.x * WalnutTetrisConfig.columns;
            float h = cell.y * WalnutTetrisConfig.rows;
            Vector3 bottomLeft = controller.GetCellCenter(new Vector2Int(0, 0)) - new Vector3(cell.x * 0.5f, cell.y * 0.5f, 0f);
            Vector3 center = bottomLeft + new Vector3(w * 0.5f, h * 0.5f, 0f);
            float bw = cell.x * WalnutTetrisConfig.redBorderWidth;

            CreateEdge(controller, new Vector3(center.x, bottomLeft.y - bw * 0.5f, 0f), w + bw * 2f, bw, 0f);
            CreateEdge(controller, new Vector3(center.x, bottomLeft.y + h + bw * 0.5f, 0f), w + bw * 2f, bw, 180f);
            CreateEdge(controller, new Vector3(bottomLeft.x - bw * 0.5f, center.y, 0f), h + bw * 2f, bw, 90f);
            CreateEdge(controller, new Vector3(bottomLeft.x + w + bw * 0.5f, center.y, 0f), h + bw * 2f, bw, -90f);
        }

        private void CreateEdge(WalnutTetrisController controller, Vector3 position, float length, float thickness, float angle)
        {
            if (tiledSprite == null)
            {
                var edge = controller.CreateRectangle(transform, position, new Vector2(length, thickness),
                    new Color(0.85f, 0.25f, 0.2f, 0.9f), WalnutTetrisConfig.redBorderSortOrder);
                edge.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                return;
            }

            var go = new GameObject("BorderEdge");
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            // The stripe texture repeats along its vertical axis.
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle + 90f);
            float spriteWidth = tiledSprite.bounds.size.x;
            float scale = thickness / spriteWidth;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "up";
            sr.sortingOrder = WalnutTetrisConfig.redBorderSortOrder;
            sr.sprite = tiledSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(spriteWidth, length / scale);
            sr.color = new Color(1f, 0.9f, 0.8f, 0.95f);
        }

        private void OnDestroy()
        {
            if (tiledSprite != null) Destroy(tiledSprite);
        }
    }
}
