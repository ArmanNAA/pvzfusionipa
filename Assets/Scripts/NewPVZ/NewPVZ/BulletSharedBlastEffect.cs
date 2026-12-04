using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace NewPVZ
{
    [CreateAssetMenu(fileName = "BulletSharedBlast", menuName = "配置文件/子弹命中/同排均摊爆炸")]
    public sealed class BulletSharedBlastEffect : BulletHitEffect
    {
        [Min(0f)]
        public float radiusInCells = 1f;

        public override void Apply(in BulletHitContext hit)
        {
            if (GridManager.Instance == null || hit.Target is not ZombieEntity || hit.Damage <= 0f || hit.Bullet == null)
                return;

            Bounds cellBounds = GridManager.Instance.GetBoundsFromGrid(0, hit.Row);
            float halfWidth = Mathf.Max(0f, radiusInCells) * cellBounds.size.x;
            float minX = hit.Position.x - halfWidth;
            float maxX = hit.Position.x + halfWidth;
            float queryRadius = Mathf.Sqrt(halfWidth * halfWidth + cellBounds.extents.y * cellBounds.extents.y);

            using PooledObject<List<HealthComponent>> pooled = ListPool<HealthComponent>.Get(out List<HealthComponent> targets);
            foreach (ZombieEntity zombie in ExplosionComponent.QueryZombies(hit.Bullet, new Vector2(hit.Position.x, cellBounds.center.y), queryRadius))
            {
                if (zombie == null || zombie.theRow != hit.Row) continue;
                float x = zombie.transform.position.x;
                if (x < minX || x > maxX) continue;
                if (zombie.TryGetEntityComponent(out HealthComponent health) && health.Health > 0f && !health.isDead)
                    targets.Add(health);
            }

            if (targets.Count == 0) return;
            float splitDamage = hit.Damage / targets.Count;
            for (int i = 0; i < targets.Count; i++)
                targets[i].TakeDamage(splitDamage, ZombieDeathReason.Normal, ShieldDamageMode.HitBoth, true);
        }
    }
}
