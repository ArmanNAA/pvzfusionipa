using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    public sealed class SpriteContactGeometry : ScriptableObject
    {
        [Serializable]
        public struct Shape
        {
            public Sprite Sprite;
            public Vector2[] Vertices;
        }

        private static Dictionary<Sprite, Vector2[]> verticesBySprite;
        public List<Shape> Shapes = new List<Shape>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearCache()
        {
            verticesBySprite = null;
        }

        internal static float GetBottom(SpriteRenderer renderer, Vector2[] vertices)
        {
            if (renderer == null || vertices == null || vertices.Length == 0)
                return renderer != null ? renderer.transform.position.y : 0f;

            Matrix4x4 l2w = renderer.localToWorldMatrix;
            float signX = renderer.flipX ? -1f : 1f;
            float signY = renderer.flipY ? -1f : 1f;
            float minY = float.PositiveInfinity;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 local = new Vector3(vertices[i].x * signX, vertices[i].y * signY, 0f);
                float worldY = l2w.MultiplyPoint3x4(local).y;
                if (worldY < minY) minY = worldY;
            }
            return minY;
        }

        internal static Vector2[] GetVertices(Sprite sprite)
        {
            if (sprite == null) return Array.Empty<Vector2>();

            if (verticesBySprite == null)
            {
                verticesBySprite = new Dictionary<Sprite, Vector2[]>();
                SpriteContactGeometry asset = Resources.Load<SpriteContactGeometry>("second/data/SpriteContactGeometry");
                if (asset != null && asset.Shapes != null)
                {
                    foreach (Shape s in asset.Shapes)
                    {
                        if (s.Sprite != null && s.Vertices != null && s.Vertices.Length > 0)
                            verticesBySprite[s.Sprite] = s.Vertices;
                    }
                }
            }

            if (verticesBySprite.TryGetValue(sprite, out Vector2[] cached))
                return cached;

            Vector2[] verts;
            int shapeCount = sprite.GetPhysicsShapeCount();
            if (shapeCount > 0)
            {
                List<Vector2> all = new List<Vector2>();
                List<Vector2> buf = new List<Vector2>();
                for (int i = 0; i < shapeCount; i++)
                {
                    buf.Clear();
                    sprite.GetPhysicsShape(i, buf);
                    all.AddRange(buf);
                }
                verts = all.ToArray();
            }
            else
            {
                verts = sprite.vertices ?? Array.Empty<Vector2>();
            }

            verticesBySprite.Add(sprite, verts);
            return verts;
        }
    }
}
