using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;

namespace GardenTerrain
{
    [CreateAssetMenu(fileName = "DualGridRenderTile", menuName = "GardenTerrain/DualGridRenderTile")]
    public class DualGridRenderTile : TileBase
    {
        [Range(0, 15)] public int grassCorners;
        public Sprite geometry;
        [FormerlySerializedAs("textureVariations")] public Sprite[] variants;
        [Range(0, 3)] public int quarterTurns;

        public Sprite GetSprite(Vector3Int position)
        {
            if (variants == null || variants.Length == 0) return geometry;
            uint variant;
            if (variants.Length == 7)
            {
                uint hash = Hash(position.x >> 1, position.y >> 1, grassCorners);
                uint offset = (uint)((position.x & 1) | ((position.y & 1) << 1));
                variant = (hash + offset * (((hash >> 3) & 3u) * 2u + 1u)) & 7u;
            }
            else
            {
                variant = Hash(position.x, position.y, grassCorners) % ((uint)variants.Length + 1u);
            }

            Sprite selected = variant == 0 ? geometry : variants[variant - 1u];
            return selected != null && selected.rect.width > 0f && selected.rect.height > 0f
                ? selected : geometry;
        }

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData data)
        {
            data.sprite = GetSprite(position);
            data.color = Color.white;
            var rotation = quarterTurns == 0 ? Matrix4x4.identity
                : Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -90f * quarterTurns));
            data.transform = rotation;
            var grid = tilemap.GetComponent<Tilemap>()?.layoutGrid;
            if (grid == null || grid.cellLayout != GridLayout.CellLayout.Rectangle || data.sprite == null)
                return;

            // Atlas tiles have their own world sizes. Match the painted quad to its
            // rectangular render cell so a non-unit lawn grid has no seams.
            var size = data.sprite.bounds.size;
            var cell = grid.cellSize;
            if ((quarterTurns & 1) != 0)
                size = new Vector3(size.y, size.x, size.z);
            if (size.x > 0f && size.y > 0f && cell.x > 0f && cell.y > 0f)
                data.transform = Matrix4x4.Scale(new Vector3(cell.x / size.x, cell.y / size.y, 1f)) * rotation;
        }

        private static uint Hash(int x, int y, int mask)
        {
            unchecked
            {
                uint hash = (uint)x * 0x9E3779B9u ^ (uint)y * 0x85EBCA6Bu ^ (uint)mask * 0xC2B2AE35u;
                hash = (hash ^ (hash >> 16)) * 0x7FEB352Du;
                return hash ^ (hash >> 15);
            }
        }
    }
}
