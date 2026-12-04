using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    public sealed class RollingNutEntity : BulletEntity
    {
        private static readonly int rollSpeedParameter = Animator.StringToHash("RollSpeed");

        [Min(1f)]
        [SerializeField] private float maxHealth = 4000f;
        private HealthComponent health;
        private MovementComponent movement;
        private BoxCollider2D bodyCollider;
        private Animator rollAnimator;
        private Transform groundShadow;
        private float rollCircumference = 1f;
        private float launchSpeedX;
        private float groundY;
        private float floorY;
        private bool falling;
        private bool aligningShadow;

        public bool IsStopped { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            movement = GetEntityComponent<MovementComponent>();
            bodyCollider = GetComponent<BoxCollider2D>();
            rollAnimator = Visual != null ? Visual.Animator : null;
            Transform spin = transform.Find("Spin");
            if (spin != null && spin.TryGetComponent(out SpriteRenderer sr))
                rollCircumference = Mathf.Max(0.01f, sr.bounds.size.y * Mathf.PI);
            groundShadow = transform.Find("Shadow");

            health = GetEntityComponent<HealthComponent>();
            if (health == null)
            {
                health = new HealthComponent { Health = maxHealth };
                health.InitComponent();
                AddEntityComponent(health);
            }
        }

        public override void InitData()
        {
            base.InitData();
            if (movement == null)
                movement = GetEntityComponent<MovementComponent>();
            IsStopped = false;
            falling = false;
            if (health != null)
            {
                health.Health = maxHealth;
                health.InitComponent();
            }
        }

        internal override void Launch(Vector2 velocity)
        {
            launchSpeedX = velocity.x;
            if (EntityManager.Instance != null)
            {
                groundY = EntityManager.Instance.GetPlantPosition(theColumn, theRow).y;
                floorY = groundY + (bodyCollider != null ? bodyCollider.bounds.extents.y : 0f);
            }
            Vector2 pos = rb != null ? rb.position : (Vector2)transform.position;
            falling = pos.y > floorY;
            base.Launch(velocity);
            if (!falling)
            {
                Land();
            }
            else if (movement != null)
            {
                movement.acceleration = new Vector2(0f, Physics2D.gravity.y);
            }
            if (rollAnimator != null)
                rollAnimator.SetFloat(rollSpeedParameter, Mathf.Abs(launchSpeedX) / Mathf.Max(0.01f, rollCircumference));
            aligningShadow = groundShadow != null;
            if (aligningShadow) PlaceGroundShadow();
        }

        private void Land()
        {
            falling = false;
            if (movement != null)
            {
                movement.acceleration = Vector2.zero;
                movement.velocity = new Vector2(IsStopped ? 0f : launchSpeedX, 0f);
            }
            if (rb != null)
            {
                Vector2 p = rb.position;
                p.y = floorY;
                rb.position = p;
                rb.velocity = new Vector2(IsStopped ? 0f : launchSpeedX, 0f);
            }
        }

        public override void OnFixedUpdate(float dt)
        {
            if (falling && rb != null && rb.position.y <= floorY)
                Land();
            base.OnFixedUpdate(dt);
        }

        private void LateUpdate()
        {
            if (aligningShadow) PlaceGroundShadow();
            if (IsStopped && !IsBeingBitten())
                ResumeRolling();
        }

        private void PlaceGroundShadow()
        {
            if (groundShadow == null) return;
            Vector3 p = groundShadow.position;
            p.y = groundY;
            groundShadow.position = p;
        }

        protected override void OnHitLimitReached()
        {
            IsStopped = true;
            Land();
            if (rb != null) rb.velocity = Vector2.zero;
            if (movement != null) movement.velocity = Vector2.zero;
            if (rollAnimator != null) rollAnimator.SetFloat(rollSpeedParameter, 0f);
        }

        protected override void OnTriggerEnter2D(Collider2D collision)
        {
            if (dying || !isActiveAndEnabled) return;
            Rigidbody2D otherRb = collision.attachedRigidbody;
            if (otherRb != null && otherRb.TryGetComponent(out RollingNutEntity other))
            {
                MergeWith(other);
                return;
            }
            base.OnTriggerEnter2D(collision);
        }

        private void MergeWith(RollingNutEntity other)
        {
            if (other == null || other == this || other.dying || !other.isActiveAndEnabled) return;
            if (other.board != board || other.theRow != theRow || other.team != team) return;

            bool keepThis;
            if (IsStopped != other.IsStopped)
                keepThis = IsStopped;
            else
            {
                float x0 = rb != null ? rb.position.x : transform.position.x;
                float x1 = other.rb != null ? other.rb.position.x : other.transform.position.x;
                keepThis = Mathf.Approximately(x0, x1) ? GetInstanceID() < other.GetInstanceID() : x0 > x1;
            }

            RollingNutEntity survivor = keepThis ? this : other;
            RollingNutEntity consumed = keepThis ? other : this;

            if (survivor.health != null && consumed.health != null)
                survivor.health.Recover(consumed.health.Health);
            consumed.Die();

            ParticleManager.Instance?.CreateParticle(survivor.board, ParticleType.NutCrack, survivor.theRow, survivor.transform.position);
            if (survivor.IsStopped && !survivor.IsBeingBitten())
                survivor.ResumeRolling();
        }

        private bool IsBeingBitten()
        {
            if (board == null || board.zombies == null) return false;
            for (int i = 0; i < board.zombies.Count; i++)
            {
                ZombieEntity z = board.zombies[i];
                if (z != null && z.TryGetEntityComponent(out EatComponent eat) && eat.IsBiting(this))
                    return true;
            }
            return false;
        }

        private void ResumeRolling()
        {
            IsStopped = false;
            ResetHits();
            if (movement != null) movement.velocity = new Vector2(launchSpeedX, 0f);
            if (rb != null) rb.velocity = new Vector2(launchSpeedX, 0f);
            if (rollAnimator != null)
                rollAnimator.SetFloat(rollSpeedParameter, Mathf.Abs(launchSpeedX) / Mathf.Max(0.01f, rollCircumference));
        }
    }
}
