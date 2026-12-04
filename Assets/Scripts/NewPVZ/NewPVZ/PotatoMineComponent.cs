using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class PotatoMineComponent : EntityComponent
    {
        private enum MineState
        {
            Buried = 0,
            Rising = 1,
            Armed = 2,
        }

        [Min(0f)]
        public float armingDelay = 14f;
        public bool startsArmed;

        private MineState state;
        private float remaining;
        private float flashTime;
        private Animator animator;
        private ExplosionComponent explosion;
        private bool canFlash;

        internal bool IsArmed => state == MineState.Armed;
        public override string Name => "土豆雷组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            animator = Entity.Animator;
            explosion = Entity.GetEntityComponent<ExplosionComponent>();

            if (animator != null)
            {
                AnimatorControllerParameter[] parameters = animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                {
                    if (parameters[i].name == "flash")
                    {
                        canFlash = true;
                        break;
                    }
                }
            }

            Entity.RegisterNotice(NoticeType.AnimMineArmed, this);
            if (startsArmed || armingDelay <= 0f)
            {
                state = MineState.Armed;
                animator?.SetTrigger("rise");
                Arm();
                PlayRiseEffects();
            }
            else
            {
                state = MineState.Buried;
                remaining = armingDelay;
            }
        }

        public override void OnUpdate(float dt)
        {
            if (Entity == null || !Entity.isActiveAndEnabled) return;
            if (Entity is PlantEntity p && p.isBeingGrabbed) return;

            if (state == MineState.Buried)
            {
                remaining -= dt;
                if (remaining <= 0f)
                {
                    state = MineState.Rising;
                    animator?.SetTrigger("rise");
                    PlayRiseEffects();
                }
            }
            else if (state == MineState.Armed)
            {
                UpdateFlash(dt);
            }
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (noticeType == NoticeType.AnimMineArmed)
                Arm();
        }

        public override void OnFertizer()
        {
            SkipBuriedDelay();
        }

        internal void SkipBuriedDelay()
        {
            if (state == MineState.Buried)
            {
                remaining = 0f;
                state = MineState.Rising;
                animator?.SetTrigger("rise");
                PlayRiseEffects();
            }
        }

        internal void TryTrigger(Collider2D other)
        {
            if (!IsArmed || other == null || explosion == null || Entity == null)
                return;

            Rigidbody2D rb = other.attachedRigidbody;
            ZombieEntity zombie = rb != null ? rb.GetComponent<ZombieEntity>() : other.GetComponentInParent<ZombieEntity>();
            if (!IsTarget(zombie))
                return;

            float cellWidth = GridManager.Instance != null
                ? GridManager.Instance.GetBoundsFromGrid(Entity.theColumn, Entity.theRow).size.x
                : 1.3f;
            float worldRadius = Mathf.Max(0.1f, explosion.radius * 0.5f * cellWidth * 2f);
            Vector3 center = Entity.transform.position.Add(y: 0.25f);
            explosion.Explode(center, worldRadius, ParticleType.PotatoExplosion, SoundType.PotatoMine, ZombieDeathReason.Normal);
        }

        private void Arm()
        {
            state = MineState.Armed;
            flashTime = 0f;
            if (Entity != null && Entity.TryGetComponent(out PotatoMineTrigger trigger) && trigger != null)
                trigger.WakeOverlaps();
        }

        private void UpdateFlash(float dt)
        {
            if (!canFlash || animator == null) return;
            flashTime -= dt;
            if (flashTime <= 0f)
            {
                flashTime = GetFlashInterval();
                animator.SetTrigger("flash");
            }
        }

        private float GetFlashInterval()
        {
            if (Entity == null || Entity.board == null) return 6f;
            float myX = Entity.transform.position.x;
            float minDist = float.PositiveInfinity;
            var zombies = Entity.board.zombies;
            for (int i = 0; i < zombies.Count; i++)
            {
                ZombieEntity z = zombies[i];
                if (IsTarget(z))
                {
                    float dx = Mathf.Abs(z.transform.position.x - myX);
                    if (dx < minDist) minDist = dx;
                }
            }

            if (minDist <= 1.2f) return 0.2f;
            if (minDist <= 3.0f) return 1f;
            return 6f;
        }

        private bool IsTarget(GameEntity target)
        {
            return target is ZombieEntity z && z.IsThreat && !z.IgnoresGroundMines && !z.IsAirborne &&
                   Entity != null && z.theRow == Entity.theRow && z.team != Entity.team;
        }

        private void PlayRiseEffects()
        {
            GameAPP.audioManager?.PlaySound(SoundType.DirtRise, 0.5f);
            if (Entity != null)
            {
                Vector3 pos = Entity.transform.position.Add(y: 0.2f);
                ParticleManager.Instance?.CreateParticle(Entity.board, ParticleType.PotatoRise, Entity.theRow, pos);
            }
        }
    }
}
