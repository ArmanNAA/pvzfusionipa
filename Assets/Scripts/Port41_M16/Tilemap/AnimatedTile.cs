using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace UnityEngine.Tilemaps
{
    public class AnimatedTile : TileBase
    {
        public Sprite[] m_AnimatedSprites;
        public float m_MinSpeed = 1f;
        public float m_MaxSpeed = 1f;
        public float m_AnimationStartTime;
        public int m_AnimationStartFrame;
        public Tile.ColliderType m_TileColliderType;
        public Matrix4x4 m_Transform = Matrix4x4.identity;

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            if (m_AnimatedSprites != null && m_AnimatedSprites.Length > 0)
                tileData.sprite = m_AnimatedSprites[0];
            tileData.colliderType = m_TileColliderType;
            tileData.transform = m_Transform;
        }
    }
}
