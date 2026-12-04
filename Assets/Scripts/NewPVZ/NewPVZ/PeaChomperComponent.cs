using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class PeaChomperComponent : EntityComponent
    {
        private enum Phase
        {
            Ready = 0,
            Outbound = 1,
            Biting = 2,
            Returning = 3,
            Chewing = 4,
        }

        public const float spitWindup = 0.1f;
        public const string burrowBodyName = "BurrowBody";

        private static readonly int groundYId = Shader.PropertyToID("_GroundY");
        private static readonly int groundClipEnabledId = Shader.PropertyToID("_GroundClipEnabled");

        [Min(0f)]
        public float swallowCooldown = 40f;

        private Animator animator;
        private int shootLayer = -1;
        private Transform body;
        private SpriteRenderer[] burrowRenderers;
        private MaterialPropertyBlock groundProperties;
        private Collider2D groundCollider;
        private Vector3 homeOffset;
        private ShootComponent shooter;
        private ZombieEntity target;
        private Phase phase;
        private bool restoreCollider;
        private float cooldownRemaining;
        private float spitRemaining;

        public override string Name => "潜地豌豆大嘴花组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            animator = Entity.Animator;
            if (animator != null)
                shootLayer = animator.GetLayerIndex("Shoot");

            if (Entity.Visual != null)
            {
                body = Entity.Visual.transform.Find(burrowBodyName);
                if (body != null)
                    homeOffset = body.localPosition;
                Transform rig = Entity.Visual.transform.Find("Rig");
                if (rig != null)
                    burrowRenderers = rig.GetComponentsInChildren<SpriteRenderer>(true);
            }

            groundProperties = new MaterialPropertyBlock();
            SetGroundHeight();

            groundCollider = Entity.GetComponent<Collider2D>();
            shooter = Entity.GetEntityComponent<ShootComponent>();

            Entity.RegisterNotice(NoticeType.AnimSubmerged, this);
            Entity.RegisterNotice(NoticeType.AnimResurfaced, this);
            Entity.RegisterNotice(NoticeType.AnimBite, this);
            Entity.RegisterNotice(NoticeType.AnimBurrowDirt, this);

            if (Entity is PlantEntity plant)
                plant.Moved += FollowPlantMove;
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

            ZombieEntity candidate = FindClosestTarget();
            if (candidate != null)
            {
                target = candidate;
                phase = Phase.Outbound;
                if (shooter != null) shooter.enabled = false;
                animator.SetTrigger("burrow");
            }
        }

        public override void OnUpdate(float dt)
        {
            if (!CanAct()) return;

            if (phase == Phase.Chewing)
            {
                cooldownRemaining = Mathf.Max(0f, cooldownRemaining - dt);
                if (spitRemaining > 0f)
                {
                    spitRemaining -= dt;
                    if (spitRemaining <= 0f)
                        Entity.Notice(NoticeType.StartShoot);
                }

                if (cooldownRemaining <= 0f)
                {
                    phase = Phase.Ready;
                    animator?.SetBool("chewing", false);
                    animator?.ResetTrigger("shoot");
                }
            }

            if (shootLayer >= 0 && animator != null)
            {
                float targetWeight = phase == Phase.Ready && !animator.IsInTransition(0) &&
                    animator.GetCurrentAnimatorStateInfo(0).IsName("ready") ? 0.001f : 0f;
                if (phase == Phase.Ready)
                    animator.SetLayerWeight(shootLayer, Mathf.Max(0.001f, animator.GetLayerWeight(shootLayer)));
                else if (phase != Phase.Outbound && phase != Phase.Biting)
                    animator.SetLayerWeight(shootLayer, targetWeight);
            }
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (!CanAct()) return;

            switch (noticeType)
            {
                case NoticeType.AnimBurrowDirt:
                    RaiseDirt();
                    break;
                case NoticeType.AnimSubmerged:
                    if (groundCollider != null && groundCollider.enabled)
                    {
                        restoreCollider = true;
                        groundCollider.enabled = false;
                    }
                    animator?.SetBool("chewing", true);
                    cooldownRemaining = swallowCooldown;
                    spitRemaining = Mathf.Max(0f, swallowCooldown - spitWindup);
                    break;
                case NoticeType.AnimResurfaced:
                    Resurface();
                    break;
                case NoticeType.AnimBite:
                    Bite();
                    break;
            }
        }

        private ZombieEntity FindClosestTarget()
        {
            if (Entity == null || Entity.board == null) return null;
            float myX = Entity.transform.position.x;
            ZombieEntity best = null;
            float bestDist = float.PositiveInfinity;
            var zombies = Entity.board.zombies;
            for (int i = 0; i < zombies.Count; i++)
            {
                ZombieEntity z = zombies[i];
                if (!ChomperComponent.CanSwallow(Entity, z)) continue;
                float dx = z.transform.position.x - myX;
                if (dx >= -0.25f && dx < bestDist)
                {
                    bestDist = dx;
                    best = z;
                }
            }
            return best;
        }

        private void Resurface()
        {
            if (body != null)
            {
                if (phase == Phase.Outbound && target != null && ChomperComponent.CanSwallow(Entity, target))
                {
                    Vector3 p = target.transform.position;
                    body.position = new Vector3(p.x, Entity.transform.position.y + homeOffset.y, body.position.z);
                    phase = Phase.Biting;
                    animator?.SetBool("atTarget", true);
                }
                else
                {
                    body.localPosition = homeOffset;
                    phase = Phase.Chewing;
                    animator?.SetBool("atTarget", false);
                    FinishReturn();
                }
            }

            SetGroundHeight();
            GameAPP.audioManager?.PlaySound(SoundType.DirtRise, 0.5f);
            RaiseDirt();
        }

        private void Bite()
        {
            GameAPP.audioManager?.PlaySound(SoundType.BigChomp, 0.5f);

            if (target != null && ChomperComponent.CanSwallow(Entity, target))
            {
                float maxRange = GridManager.Instance != null
                    ? GridManager.Instance.GetBoundsFromGrid(Entity.theColumn, Entity.theRow).size.x * 2f
                    : 3f;
                if (body == null || Mathf.Abs(target.transform.position.x - body.position.x) <= maxRange)
                    target.Die(ZombieDeathReason.InstantDisappear);
            }

            target = null;
            phase = Phase.Returning;
            FinishReturn();
        }

        private void FinishReturn()
        {
            if (restoreCollider && groundCollider != null)
            {
                groundCollider.enabled = true;
                restoreCollider = false;
            }
            if (shooter != null)
                shooter.enabled = true;
            if (body != null)
                body.localPosition = homeOffset;
        }

        private void FollowPlantMove(Vector3 offset)
        {
            if (body != null)
                body.position += offset;
            SetGroundHeight();
        }

        private void RaiseDirt()
        {
            if (Entity == null) return;
            Vector3 pos = body != null ? body.position : Entity.transform.position;
            ParticleManager.Instance?.CreateParticle(Entity.board, ParticleType.BurrowDirt, Entity.theRow, pos);
        }

        private void SetGroundHeight()
        {
            if (Entity == null || burrowRenderers == null || groundProperties == null) return;
            float gy = Entity.transform.position.y;
            for (int i = 0; i < burrowRenderers.Length; i++)
            {
                SpriteRenderer sr = burrowRenderers[i];
                if (sr == null) continue;
                sr.GetPropertyBlock(groundProperties);
                groundProperties.SetFloat(groundYId, gy);
                groundProperties.SetFloat(groundClipEnabledId, 1f);
                sr.SetPropertyBlock(groundProperties);
            }
        }
    }
}
