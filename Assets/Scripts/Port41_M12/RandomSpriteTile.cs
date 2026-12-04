using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "RandomSpriteTile", menuName = "Tiles/RandomSpriteTile")]
public class RandomSpriteTile : TileBase
{
    public Sprite[] variants;
    public float[] contentHeightPx;
    public float[] contentBottomPx;
    public float targetHeight = 1f;
    public float sinkY;

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        if (variants != null && variants.Length > 0)
        {
            uint h = (uint)(position.x * 374761393 + position.y * 668265263);
            tileData.sprite = variants[h % (uint)variants.Length];
            tileData.color = Color.white;
        }
    }
}
