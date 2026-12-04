using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public class EatComponent : EntityComponent
    {
        private Animator animator;
        private MovementComponent movement;
        private Collider2D[] sensors;
        private bool bitingEnabled = true;
        private readonly HashSet<Collider2D> contacts = new HashSet<Collider2D>();

        public GameEntity Target { get; private set; }
        public override string Name => "啃咬组件";

        private bool IsHeadless => Entity is ZombieEntity z && z.HasLostHead;

        private float WorldX => movement != null && movement.rb != null
            ? movement.rb.position.x
            : (Entity != null ? Entity.transform.position.x : 0f);

        public override void InitComponent()
        {
            if (Entity == null) return;
            animator = Entity.Animator;
            movement = Entity.GetEntityComponent<MovementComponent>();
            sensors = Entity.GetComponentsInChildren<Collider2D>(true);
            Entity.RegisterNotice(NoticeType.AnimEat, this);
            SetTarget(null);
        }

        public void ClearContacts()
        {
            contacts.Clear();
            SetTarget(null);
        }

        public override void OnTriggerEnter(Collider2D collider)
        {
            if (collider == null) return;
            GameEntity candidate = GetEdibleTarget(collider);
            if (candidate != null)
                contacts.Add(collider);
        }

        public void TrackCollider(Collider2D collider)
        {
            if (collider == null) return;
            if (GetEdibleTarget(collider) != null)
                contacts.Add(collider);
        }

        public void UntrackCollider(Collider2D collider)
        {
            if (collider == null) return;
            contacts.Remove(collider);
            if (Target != null && !CanBite(Target))
                SetTarget(null);
        }

        public override void OnFixedUpdate(float dt)
        {
            if (IsHeadless || Entity == null || !Entity.isActiveAndEnabled)
            {
                if (Target != null) SetTarget(null);
                return;
            }

            if (movement == null)
                movement = Entity.GetEntityComponent<MovementComponent>();

            contacts.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);

            GameEntity best = null;
            float bestX = float.NegativeInfinity;
            float worldX = WorldX;

            foreach (Collider2D c in contacts)
            {
                GameEntity candidate = GetEdibleTarget(c);
                if (!IsBiteCandidate(candidate) || !IsOverlapping(c))
                    continue;
                float cx = candidate.transform.position.x;
                if (cx <= worldX + 1.5f && cx > bestX)
                {
                    bestX = cx;
                    best = candidate;
                }
            }

            if (best != Target)
                SetTarget(best);
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (noticeType != NoticeType.AnimEat) return;
            if (IsHeadless || Entity == null || !Entity.isActiveAndEnabled) return;

            if (Target == null || !CanBite(Target) || (Entity.board != null && Target.board != Entity.board))
            {
                SetTarget(null);
                return;
            }

            DamageComponent dmg = Entity.GetEntityComponent<DamageComponent>();
            float biteDamage = dmg != null ? dmg.attackDamage : 50f;

            if (Target.TryGetEntityComponent(out HealthComponent targetHealth) && targetHealth != null)
                targetHealth.TakeDamage(biteDamage);

            SoundType sound = Target.isHard ? SoundType.SoftChomp : SoundType.Chomp;
            GameAPP.audioManager?.PlaySound(sound, 0.5f);

            ParticleType particle = Target.isHard ? ParticleType.NutBite : ParticleType.PeaSplat;
            ParticleManager.Instance?.CreateParticle(Entity.board, particle, Entity.theRow, Target.transform.position);
        }

        internal bool IsBiting(GameEntity target)
        {
            return target != null && target == Target && !IsHeadless && bitingEnabled && CanBite(target);
        }

        internal void SetBitingEnabled(bool enabled)
        {
            bitingEnabled = enabled;
            SetTarget(enabled ? Target : null);
        }

        internal void OnHeadLost()
        {
            contacts.Clear();
            SetTarget(null);

            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
                if (!animator.IsInTransition(0) && (info.IsName("eat") || info.IsName("eatAngry") || info.IsName("attack") || info.IsName("water_attack")))
                {
                    string walkState = info.IsName("eatAngry") ? "walkAngry" : (info.IsName("water_attack") ? "swim" : "walk");
                    animator.Play(Animator.StringToHash(walkState), 0, info.normalizedTime % 1f);
                }
            }

            if (movement == null && Entity != null)
                movement = Entity.GetEntityComponent<MovementComponent>();
            if (movement != null)
            {
                movement.CanMove = true;
                if (movement.rb != null)
                    movement.rb.velocity = movement.velocity;
            }
        }

        internal void SetTarget(GameEntity target)
        {
            Target = target;
            bool attacking = target != null && bitingEnabled;
            bool moving = !attacking;

            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                animator.SetBool("Attacking", attacking);
                animator.SetBool("Moving", moving);
            }

            if (movement == null && Entity != null)
                movement = Entity.GetEntityComponent<MovementComponent>();
            if (movement != null)
            {
                movement.CanMove = moving;
                if (!moving && movement.rb != null)
                    movement.rb.velocity = Vector2.zero;
            }
        }

        private static GameEntity GetEdibleTarget(Collider2D collider)
        {
            return collider != null ? collider.GetComponentInParent<GameEntity>() : null;
        }

        private bool IsBiteCandidate(GameEntity target)
        {
            if (target == null || !target.isActiveAndEnabled || target.IsDead || Entity == null)
                return false;
            if (target.team == Entity.team || target.theRow != Entity.theRow)
                return false;
            if (target is PlantEntity plant && (plant.isBeingGrabbed || plant.isOffGround))
                return false;
            return target.TryGetEntityComponent(out HealthComponent hc) && hc != null && hc.Health > 0f;
        }

        private bool CanBite(GameEntity target)
        {
            if (!IsBiteCandidate(target)) return false;
            foreach (Collider2D c in contacts)
            {
                if (c != null && GetEdibleTarget(c) == target && IsOverlapping(c))
                    return true;
            }
            return false;
        }

        private bool IsOverlapping(Collider2D other)
        {
            if (other == null || !other.enabled || !other.gameObject.activeInHierarchy || sensors == null)
                return false;
            for (int i = 0; i < sensors.Length; i++)
            {
                Collider2D s = sensors[i];
                if (s != null && s.enabled && s.gameObject.activeInHierarchy && s.Distance(other).isOverlapped)
                    return true;
            }
            return false;
        }

        private bool IsRegistered(GameEntity target)
        {
            return Entity?.board != null && target is PlantEntity p && Entity.board.plants.Contains(p);
        }
    }
}
