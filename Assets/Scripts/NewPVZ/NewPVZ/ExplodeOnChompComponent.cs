using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class ExplodeOnChompComponent : EntityComponent
    {
        [Min(0f)]
        public float radius = 1.5f;
        [Min(0)]
        public int rowRadius = 1;

        private DamageComponent damage;

        public override string Name => "吞咽爆炸组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            Entity.TryGetEntityComponent(out damage);
            if (Entity.TryGetEntityComponent(out ChomperComponent chomper) && chomper != null)
                chomper.ChewingStarted += Explode;
        }

        private void Explode()
        {
            if (Entity == null || !Entity.isActiveAndEnabled) return;

            float cellWidth = GridManager.Instance != null ? GridManager.Instance.columnWidth : 1f;
            Vector3 center = GridManager.Instance != null
                ? GridManager.Instance.GetBoundsFromGrid(Entity.theColumn, Entity.theRow).center
                : Entity.transform.position + Vector3.right * 0.5f;
            float dmg = damage != null ? damage.attackDamage : 1800f;

            HashSet<HealthComponent> targets = ExplosionComponent.FindTargets(Entity, center, radius * cellWidth, rowRadius);
            foreach (HealthComponent hc in targets)
            {
                hc?.TakeDamage(dmg, ZombieDeathReason.Ash, ShieldDamageMode.Bypass, true);
            }

            ExplosionComponent.PlayEffects(Entity.board, Entity.theRow, center, ParticleType.CherryExplosion, SoundType.CherryBomb);
        }
    }
}
