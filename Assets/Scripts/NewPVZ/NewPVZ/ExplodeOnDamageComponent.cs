using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class ExplodeOnDamageComponent : EntityComponent
    {
        public enum ExplosionKind
        {
            Cherry = 0,
            PotatoCell = 1,
        }

        [Min(1f)]
        public float healthPerExplosion = 500f;
        [Min(0f)]
        public float radius = 1f;
        [Min(0)]
        public int rowRadius = 1;
        public ExplosionKind explosionKind;

        private DamageComponent damage;
        private float accumulatedLoss;

        public override string Name => "受击爆炸组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            Entity.TryGetEntityComponent(out damage);
            if (Entity.TryGetEntityComponent(out HealthComponent health) && health != null)
                health.Damaged += Explode;
        }

        private void Explode(float lostHealth)
        {
            if (lostHealth <= 0f || healthPerExplosion <= 0f || Entity == null || !Entity.isActiveAndEnabled)
                return;

            accumulatedLoss += lostHealth;
            if (accumulatedLoss < healthPerExplosion)
                return;

            int triggers = Mathf.FloorToInt(accumulatedLoss / healthPerExplosion);
            accumulatedLoss -= triggers * healthPerExplosion;

            float cellWidth = GridManager.Instance != null ? GridManager.Instance.columnWidth : 1f;
            Vector3 center = Entity.transform.position;
            float dmg = (damage != null ? damage.attackDamage : 1800f) * triggers;

            HashSet<HealthComponent> targets = ExplosionComponent.FindTargets(Entity, center, radius * cellWidth, rowRadius);
            foreach (HealthComponent hc in targets)
            {
                hc?.TakeDamage(dmg, ZombieDeathReason.Ash, ShieldDamageMode.Bypass, true);
            }

            ParticleType particle = explosionKind == ExplosionKind.PotatoCell ? ParticleType.PotatoExplosion : ParticleType.CherryExplosion;
            SoundType sound = explosionKind == ExplosionKind.PotatoCell ? SoundType.PotatoMine : SoundType.CherryBomb;
            ExplosionComponent.PlayEffects(Entity.board, Entity.theRow, center, particle, sound);
        }
    }
}
