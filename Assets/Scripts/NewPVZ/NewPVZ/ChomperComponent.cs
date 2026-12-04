using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class ChomperComponent : EntityComponent
    {
        private enum Phase
        {
            Ready = 0,
            Biting = 1,
            Chewing = 2,
        }

        [Min(0f)]
        public float biteRangeCells = 1.5f;
        [Min(0f)]
        public float chewDuration = 40f;

        private readonly List<Collider2D> hits = new List<Collider2D>();
        private Animator animator;
        private ZombieEntity target;
        private Phase phase;
        private float chewRemaining;

        internal event Action ChewingStarted;
        internal event Action<float> ChewingUpdated;
        internal event Action SwallowStarted;

        internal bool IsChewing => phase == Phase.Chewing;
        public override string Name => "大嘴花组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            animator = Entity.Animator;
            Entity.RegisterNotice(NoticeType.AnimBite, this);
        }

        private bool CanAct()
        {
            return Entity != null && Entity.isActiveAndEnabled && !Entity.IsDead &&
                   !(Entity is PlantEntity p && (p.isAsleep || p.isBeingGrabbed));
        }

        public override void OnFixedUpdate(float dt)
        {
            if (!CanAct() || phase != Phase.Ready || animator == null)
                return;

            if (animator.IsInTransition(0) || !animator.GetCurrentAnimatorStateInfo(0).IsName("idle"))
                return;

            ZombieEntity candidate = FindClosestTarget(Entity, biteRangeCells, hits);
            if (candidate != null)
            {
                target = candidate;
                phase = Phase.Biting;
                animator.ResetTrigger("idle");
                animator.SetTrigger("bite");
            }
        }

        public override void OnUpdate(float dt)
        {
            if (!CanAct() || phase != Phase.Chewing)
                return;

            chewRemaining = Mathf.Max(0f, chewRemaining - dt);
            ChewingUpdated?.Invoke(chewDuration - chewRemaining);

            if (chewRemaining <= 0f)
            {
                phase = Phase.Ready;
                if (animator != null)
                {
                    animator.ResetTrigger("chew");
                    animator.SetTrigger("swallow");
                }
                SwallowStarted?.Invoke();
            }
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (noticeType != NoticeType.AnimBite || !CanAct())
                return;

            GameAPP.audioManager?.PlaySound(SoundType.BigChomp, 0.5f);

            if (target != null && IsStillInBiteBox(target))
            {
                target.Die(ZombieDeathReason.InstantDisappear);
                target = null;
                phase = Phase.Chewing;
                chewRemaining = chewDuration;
                animator?.SetTrigger("chew");
                ChewingStarted?.Invoke();
            }
            else
            {
                target = null;
                phase = Phase.Ready;
                animator?.SetTrigger("idle");
            }
        }

        public override void OnFertizer()
        {
            if (phase == Phase.Chewing)
                chewRemaining = 0f;
        }

        internal static bool CanSwallow(GameEntity chomper, ZombieEntity zombie)
        {
            if (zombie == null || !zombie.IsThreat || chomper == null || zombie.board != chomper.board || zombie.team == chomper.team)
                return false;
            return zombie.theRow == chomper.theRow && !zombie.IsAirborne;
        }

        internal static ZombieEntity FindClosestTarget(GameEntity chomper, float rangeCells, List<Collider2D> hits)
        {
            if (chomper == null || hits == null) return null;
            QueryBiteBox(chomper, chomper.transform.position.x, rangeCells, hits);

            ZombieEntity best = null;
            float bestDist = float.PositiveInfinity;
            float originX = chomper.transform.position.x;

            for (int i = 0; i < hits.Count; i++)
            {
                Collider2D c = hits[i];
                if (c == null) continue;
                Rigidbody2D rb = c.attachedRigidbody;
                ZombieEntity z = rb != null ? rb.GetComponent<ZombieEntity>() : c.GetComponentInParent<ZombieEntity>();
                if (!CanSwallow(chomper, z)) continue;

                float dist = Mathf.Abs(z.transform.position.x - originX);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = z;
                }
            }
            hits.Clear();
            return best;
        }

        private bool IsStillInBiteBox(ZombieEntity zombie)
        {
            if (!CanSwallow(Entity, zombie)) return false;
            QueryBiteBox(Entity, Entity.transform.position.x, biteRangeCells, hits);
            bool found = false;
            for (int i = 0; i < hits.Count; i++)
            {
                Collider2D c = hits[i];
                if (c == null) continue;
                Rigidbody2D rb = c.attachedRigidbody;
                ZombieEntity z = rb != null ? rb.GetComponent<ZombieEntity>() : c.GetComponentInParent<ZombieEntity>();
                if (z == zombie)
                {
                    found = true;
                    break;
                }
            }
            hits.Clear();
            return found;
        }

        private static void QueryBiteBox(GameEntity chomper, float frontX, float rangeCells, List<Collider2D> hits)
        {
            hits.Clear();
            if (chomper == null || GridManager.Instance == null) return;
            Bounds b = GridManager.Instance.GetBoundsFromGrid(chomper.theColumn, chomper.theRow);
            float width = Mathf.Max(0.1f, rangeCells * b.size.x);
            Vector2 center = new Vector2(frontX + width * 0.5f, b.center.y);
            Vector2 size = new Vector2(width, b.size.y * 0.9f);
            Physics2D.OverlapBox(center, size, 0f, ZombieEntity.CreateDamageFilter(), hits);
        }
    }
}
