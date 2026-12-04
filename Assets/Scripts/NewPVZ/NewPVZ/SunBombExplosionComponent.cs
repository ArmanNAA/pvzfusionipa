using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class SunBombExplosionComponent : ExplosionComponent
    {
        private const int sunValue = 25;
        private const int maxSunCount = 24;

        private int sunCount;

        protected override ParticleType ExplosionParticle => ParticleType.SunBombCloud;
        public override string Name => "阳光炸弹爆炸组件";

        protected override void HitZombie(HealthComponent health, float attackDamage, ZombieDeathReason deathReason)
        {
            if (health == null || health.Entity == null) return;
            Vector3 pos = health.Entity.transform.position;
            health.TakeDamage(attackDamage, deathReason, ShieldDamageMode.Bypass, true);

            if (sunCount < maxSunCount && Entity != null && ParticleManager.Instance != null)
            {
                sunCount++;
                Particle p = ParticleManager.Instance.CreateParticle(Entity.board, ParticleType.Sun, Entity.theRow, pos);
                if (p is Sun sun)
                    sun.BeginThrow(sunValue, Entity.board != null ? Entity.board.boardCamera : null);
            }
        }
    }
}
