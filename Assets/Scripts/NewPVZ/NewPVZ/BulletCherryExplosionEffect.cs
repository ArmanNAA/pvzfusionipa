using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [CreateAssetMenu(fileName = "BulletCherryExplosion", menuName = "配置文件/子弹命中/樱桃爆炸")]
    public sealed class BulletCherryExplosionEffect : BulletHitEffect
    {
        [Min(0f)]
        [Tooltip("爆炸半径，使用世界坐标单位。")]
        public float radius = 1.5f;
        [Min(0)]
        [Tooltip("允许命中的最大行差，0 表示仅命中目标所在行。")]
        public int rowRadius = 1;

        public override void Apply(in BulletHitContext hit)
        {
            if (hit.Bullet == null) return;

            HashSet<HealthComponent> targets = ExplosionComponent.FindTargets(hit.Bullet, hit.Position, radius, rowRadius);
            foreach (HealthComponent health in targets)
            {
                if (health != null)
                    health.TakeDamage(hit.Damage, ZombieDeathReason.Ash, ShieldDamageMode.HitBoth, true);
            }

            ExplosionComponent.PlayEffects(hit.Board, hit.Row, hit.Position, ParticleType.CherryExplosion, SoundType.CherryBomb);
        }
    }
}
