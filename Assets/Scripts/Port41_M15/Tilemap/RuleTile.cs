using System;
using System.Collections.Generic;
using UnityEngine.Tilemaps;

namespace UnityEngine
{
    public class RuleTile : TileBase
    {
        [Serializable]
        public class TilingRuleOutput
        {
            public enum OutputSprite { Single = 0, Random = 1, Animation = 2 }
            public enum Transform { Fixed = 0, Rotated = 1, MirrorX = 2, MirrorY = 3, MirrorXY = 4, RotatedMirror = 5 }
            public int m_Id;
            public Sprite[] m_Sprites;
            public GameObject m_GameObject;
            public float m_MinAnimationSpeed = 1f;
            public float m_MaxAnimationSpeed = 1f;
            public float m_PerlinScale = 0.5f;
            public OutputSprite m_Output;
            public Tile.ColliderType m_ColliderType;
            public Transform m_RandomTransform;
        }

        [Serializable]
        public class TilingRule : TilingRuleOutput
        {
            public List<int> m_Neighbors = new List<int>();
            public List<Vector3Int> m_NeighborPositions = new List<Vector3Int>();
            public Transform m_RuleTransform;
        }

        public Sprite m_DefaultSprite;
        public GameObject m_DefaultGameObject;
        public Tile.ColliderType m_DefaultColliderType;
        public List<TilingRule> m_TilingRules = new List<TilingRule>();

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            tileData.sprite = m_DefaultSprite;
            tileData.gameObject = m_DefaultGameObject;
            tileData.colliderType = m_DefaultColliderType;

            foreach (var rule in m_TilingRules)
            {
                if (rule == null || rule.m_Sprites == null || rule.m_Sprites.Length == 0
                    || !MatchesNeighbors(rule, position, tilemap)) continue;

                int spriteIndex = 0;
                if (rule.m_Output == TilingRuleOutput.OutputSprite.Random)
                {
                    float scale = Mathf.Max(0.001f, rule.m_PerlinScale);
                    float noise = Mathf.PerlinNoise((position.x + 1307) * scale, (position.y + 7919) * scale);
                    spriteIndex = Mathf.Min(rule.m_Sprites.Length - 1, (int)(noise * rule.m_Sprites.Length));
                }
                tileData.sprite = rule.m_Sprites[spriteIndex] ?? m_DefaultSprite;
                tileData.gameObject = rule.m_GameObject;
                tileData.colliderType = rule.m_ColliderType;
                return;
            }
        }

        private bool MatchesNeighbors(TilingRule rule, Vector3Int position, ITilemap tilemap)
        {
            // Authored rules use Unity's tile neighbor codes: 1 = This, 2 = NotThis.
            for (int i = 0; i < Mathf.Min(rule.m_Neighbors.Count, rule.m_NeighborPositions.Count); i++)
            {
                int filter = rule.m_Neighbors[i];
                if (filter == 0) continue;
                bool sameTile = tilemap.GetTile(position + rule.m_NeighborPositions[i]) == this;
                if ((filter == 1 && !sameTile) || (filter == 2 && sameTile)) return false;
            }
            return true;
        }
    }
}
