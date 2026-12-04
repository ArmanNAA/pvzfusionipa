using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace NewPVZ
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class BulletEntity : GameEntity
    {
        public BulletType bulletType;
        public ObjectPool<BulletEntity> pool;
        public Rigidbody2D rb;
        [SerializeField] private bool applyDirectDamage = true;
        [SerializeField] private BulletHitEffect[] hitEffects;

        private HashSet<GameEntity> hitTargets;
        private int hitCount;
        [Min(1)]
        public int maxHitCount = 1;

        protected virtual void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
        }

        public virtual void InitData()
        {
            dying = false;
            hitCount = 0;
            hitTargets?.Clear();
        }

        protected void ResetHits()
        {
            hitCount = 0;
            hitTargets?.Clear();
        }

        internal virtual void Launch(Vector2 velocity)
        {
            MovementComponent movement = GetEntityComponent<MovementComponent>();
            if (movement != null)
            {
                movement.rb = rb;
                movement.velocity = velocity;
                movement.acceleration = Vector2.zero;
            }
            if (rb != null)
                rb.velocity = velocity;
        }

        internal virtual void Acceleration(Vector2 acceleration)
        {
            MovementComponent movement = GetEntityComponent<MovementComponent>();
            if (movement != null)
                movement.acceleration = acceleration;
        }

        protected override void OnDeath()
        {
            hitTargets?.Clear();
            board?.bullets.Remove(this);
            if (pool != null)
                pool.Release(this);
            else
                Destroy(gameObject);
        }

        protected virtual void OnHitLimitReached()
        {
            Die();
        }

        protected virtual void OnTriggerEnter2D(Collider2D collision)
        {
            int limit = Mathf.Max(1, maxHitCount);
            if (dying || !isActiveAndEnabled || hitCount >= limit) return;

            GameEntity target = collision.GetComponentInParent<GameEntity>();
            if (target == null || target.IsDead || target.board != board || target.team == team || target.theRow != theRow)
                return;

            if (target is ZombieEntity zombie && zombie.IsAirborne)
                return;

            if (!target.TryGetEntityComponent(out HealthComponent targetHealth))
                return;

            if (limit > 1)
            {
                if (hitTargets == null) hitTargets = new HashSet<GameEntity>();
                if (!hitTargets.Add(target)) return;
            }

            hitCount++;
            bool limitReached = hitCount >= limit;
            Vector3 hitPos = transform.position;
            DamageComponent dmgComp = GetEntityComponent<DamageComponent>();
            float damage = dmgComp != null ? dmgComp.attackDamage : 0f;

            BulletHitContext ctx = new BulletHitContext(this, target, hitPos, damage);
            if (applyDirectDamage && damage > 0f)
                targetHealth.TakeDamage(damage, ZombieDeathReason.Normal, ShieldDamageMode.Block, true);

            if (hitEffects != null)
            {
                for (int i = 0; i < hitEffects.Length; i++)
                    hitEffects[i]?.Apply(in ctx);
            }

            if (ctx.ImpactArmor != null && ctx.ImpactArmor.ReplacesBulletHitSound)
                ctx.ImpactArmor.PlayBulletHitSound();

            if (limitReached)
                OnHitLimitReached();
        }
    }
}
