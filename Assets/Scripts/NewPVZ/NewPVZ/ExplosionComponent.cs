using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public class ExplosionComponent : EntityComponent
    {
        private static LayerMask? zombieMask;

        [Min(0f)]
        public float radius = 2f;
        [Min(0)]
        public int rowRadius = 1;
        [Min(0.1f)]
        public float fallbackDelay = 1.5f;
        public bool manualTrigger;
        [Min(0f)]
        public float shotDamageMultiplier;

        internal event Action<Vector3> Exploded;

        private float fuseTime;
        private bool exploded;

        protected virtual ParticleType ExplosionParticle => ParticleType.CherryExplosion;
        public override string Name => "爆炸组件";

        public override void InitComponent()
        {
            if (Entity == null || manualTrigger)
                return;

            Entity.RegisterNotice(NoticeType.AnimExplode, this);
            Animator anim = Entity.Animator;
            if (anim != null && anim.runtimeAnimatorController != null)
                anim.SetTrigger("explode");

            GameAPP.audioManager?.PlaySound(SoundType.ExplodeFuse, 0.5f);
        }

        public override void OnUpdate(float dt)
        {
            if (manualTrigger || exploded) return;
            fuseTime += dt;
            if (fuseTime >= fallbackDelay)
                Explode();
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (!manualTrigger && noticeType == NoticeType.AnimExplode)
                Explode();
        }

        private void Explode()
        {
            if (Entity == null) return;
            float cellWidth = GridManager.Instance != null ? GridManager.Instance.columnWidth : 1f;
            float worldRadius = radius * 0.5f * Mathf.Max(0.1f, cellWidth) * 2f;
            Explode(Entity.transform.position, radius * cellWidth, ExplosionParticle, SoundType.CherryBomb, ZombieDeathReason.Ash);
        }

        internal void Explode(Vector3 center, float worldRadius, ParticleType particleType, SoundType soundType, ZombieDeathReason deathReason)
        {
            if (exploded || Entity == null || !Entity.isActiveAndEnabled)
                return;

            exploded = true;
            float atk = 0f;
            if (Entity.TryGetEntityComponent(out DamageComponent dmg) && dmg != null)
                atk = dmg.attackDamage;
            if (shotDamageMultiplier > 0f && Entity.TryGetEntityComponent(out ShootComponent shooter) && shooter != null)
                atk = shooter.shootDamage * shotDamageMultiplier;

            HashSet<HealthComponent> targets = FindTargets(Entity, center, worldRadius, rowRadius);
            foreach (HealthComponent hc in targets)
            {
                if (hc != null)
                    HitZombie(hc, atk, deathReason);
            }

            PlayEffects(Entity.board, Entity.theRow, center, particleType, soundType);
            Exploded?.Invoke(center);
            Entity.Die();
        }

        protected virtual void HitZombie(HealthComponent health, float attackDamage, ZombieDeathReason deathReason)
        {
            health.TakeDamage(attackDamage, deathReason, ShieldDamageMode.HitBoth, true);
        }

        internal static HashSet<HealthComponent> FindTargets(GameEntity source, Vector2 center, float worldRadius, int rowRadius)
        {
            HashSet<HealthComponent> result = new HashSet<HealthComponent>();
            if (source == null) return result;

            foreach (ZombieEntity z in QueryZombies(source, center, worldRadius))
            {
                if (z != null && Mathf.Abs(z.theRow - source.theRow) <= rowRadius && z.TryGetEntityComponent(out HealthComponent hc) && hc != null)
                    result.Add(hc);
            }
            return result;
        }

        internal static IEnumerable<ZombieEntity> QueryZombies(GameEntity source, Vector2 center, float worldRadius)
        {
            if (!zombieMask.HasValue)
                zombieMask = 1 << ZombieEntity.DamageLayer;

            Collider2D[] hits = Physics2D.OverlapCircleAll(center, worldRadius, zombieMask.Value);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null) continue;
                ZombieEntity z = hit.GetComponent<ZombieEntity>() ?? hit.GetComponentInParent<ZombieEntity>();
                if (z == null || !z.isActiveAndEnabled || z == source || z.team == source.team || z.board != source.board)
                    continue;
                yield return z;
            }
        }

        internal static void PlayEffects(Board board, int row, Vector3 center, ParticleType particleType, SoundType soundType)
        {
            ParticleManager.Instance?.CreateParticle(board, particleType, row, center);
            GameAPP.audioManager?.PlaySound(soundType, 0.5f);
            CameraControl.Instance?.Shake(0.1f, 0.1f);
        }
    }
}
