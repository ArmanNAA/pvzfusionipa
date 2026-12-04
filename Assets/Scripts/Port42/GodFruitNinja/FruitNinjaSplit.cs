using System;
using UnityEngine;

namespace GodFruitNinja
{
    public static class FruitNinjaSplit
    {
        public const float SizeRatio = 0.5f;
        public const float SliceGrace = 0.08f;

        public static int ChildDamage(int parentDamage)
        {
            return Math.Max(1, parentDamage / 3);
        }

        public static float LaunchSpeed(float mouseWorldSpeed)
        {
            float speed = 1.2f + Mathf.Max(0f, mouseWorldSpeed) * 0.12f;
            return Mathf.Min(7f, speed);
        }

        public static Vector2 LaunchDirection(Vector2 cut, int index, int count)
        {
            Vector2 dir = cut.sqrMagnitude > 0.0001f ? cut.normalized : Vector2.right;
            if (count <= 1) return dir;

            float t = Mathf.Clamp01((float)index / (count - 1));
            float angleRad = (t * 24f - 12f) * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angleRad);
            float sin = Mathf.Sin(angleRad);
            return new Vector2(dir.x * cos - dir.y * sin, dir.x * sin + dir.y * cos);
        }
    }
}
