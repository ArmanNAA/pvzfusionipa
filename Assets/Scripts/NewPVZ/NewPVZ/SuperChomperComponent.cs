using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class SuperChomperComponent : EntityComponent
    {
        private static readonly int BiteTrigger = Animator.StringToHash("bite");

        [Min(0f)]
        public float biteRangeCells = 1.5f;
        [Min(0f)]
        public float biteDamage = 200f;
        [Min(0f)]
        public float healPerBite = 100f;
        [Min(0.01f)]
        public float swallowInterval = 5f;

        private readonly List<Collider2D> hits = new List<Collider2D>();
        private Animator animator;
        private HealthComponent health;
        private double chargeElapsed;
        private int swallowCharges = 1;
        private bool canSpit;

        public override string Name => "超级大嘴花组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            animator = Entity.Animator;
            health = Entity.GetEntityComponent<HealthComponent>();
            Entity.RegisterNotice(NoticeType.AnimBite, this);
            Entity.RegisterNotice(NoticeType.AnimSpit, this);
        }

        private bool CanAct()
        {
            return Entity != null && Entity.isActiveAndEnabled && !Entity.IsDead &&
                   !(Entity is PlantEntity p && (p.isAsleep || p.isBeingGrabbed));
        }

        public override void OnUpdate(float dt)
        {
            if (!CanAct() || swallowInterval <= 0f) return;
            chargeElapsed += dt;
            if (chargeElapsed >= swallowInterval)
            {
                int gained = (int)(chargeElapsed / swallowInterval);
                chargeElapsed -= gained * swallowInterval;
                swallowCharges += gained;
            }
        }

        public override void OnFixedUpdate(float dt)
        {
            if (!CanAct() || animator == null) return;
            if (animator.IsInTransition(0) || !animator.GetCurrentAnimatorStateInfo(0).IsName("idle"))
                return;

            ZombieEntity candidate = ChomperComponent.FindClosestTarget(Entity, biteRangeCells, hits);
            if (candidate != null)
            {
                canSpit = swallowCharges > 0;
                animator.SetTrigger(BiteTrigger);
            }
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (!CanAct()) return;
            if (noticeType == NoticeType.AnimBite)
                Bite();
            else if (noticeType == NoticeType.AnimSpit && canSpit)
            {
                canSpit = false;
                Entity.Notice(NoticeType.AnimShoot);
            }
        }

        private void Bite()
        {
            GameAPP.audioManager?.PlaySound(SoundType.BigChomp, 0.5f);
            ZombieEntity target = ChomperComponent.FindClosestTarget(Entity, biteRangeCells, hits);
            if (target == null) return;

            if (swallowCharges > 0)
            {
                swallowCharges--;
                target.Die(ZombieDeathReason.InstantDisappear);
            }
            else if (target.TryGetEntityComponent(out HealthComponent hc) && hc != null)
            {
                hc.TakeDamage(biteDamage);
            }

            if (healPerBite > 0f && health != null)
                health.Recover(healPerBite);
        }

        public override void OnFertizer()
        {
            swallowCharges++;
        }
    }
}
