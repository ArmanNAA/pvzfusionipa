using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NewPVZ
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class ZombieEntity : GameEntity
    {
        private static int? damageLayer;

        public ZombieType theZombieType;
        internal Collider2D DamageCollider { get; private set; }
        internal bool IsAirborne { get; set; }
        internal bool IgnoresGroundMines { get; set; }

        [Header("死亡回收")]
        [Min(0.1f)]
        public float deathFallbackDelay = 2f;
        [SerializeField] private GameObject heldItem;
        private bool deathDestroyQueued;

        public ZombieDeathReason DeathReason { get; private set; }

        [Header("断肢外观")]
        public GameObject[] lostArmParts;
        public GameObject[] lostHeadParts;
        public SpriteRenderer damagedArmRenderer;

        [SerializeField]
        [Tooltip("出生姿态中用于确定接地面的脚部分件；同骨架变体继承基础预制体配置。")]
        private SpriteRenderer[] bodyPartGroundFeet;
        [SerializeField]
        [Tooltip("旧资源未配置脚部分件时使用的局部地面高度。")]
        private float bodyPartGroundOffset;

        private HealthComponent health;
        private SpriteRenderer[] armRenderers;
        private SpriteRenderer[] headRenderers;
        private SortingGroup bodySortingGroup;
        private float bodyPartGroundHeight;
        private bool restoreAnimationEvents;

        public bool HasLostArm { get; private set; }
        public bool HasLostHead { get; private set; }

        internal static int DamageLayer
        {
            get
            {
                if (!damageLayer.HasValue)
                    damageLayer = LayerMask.NameToLayer("Zombie");
                return damageLayer.Value;
            }
        }

        internal static ContactFilter2D CreateDamageFilter()
        {
            int layer = DamageLayer;
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(layer >= 0 ? 1 << layer : 0);
            return filter;
        }

        internal bool IsThreat => isActiveAndEnabled && !dying && !HasLostHead;

        public override void OnRegister()
        {
            DamageCollider = GetComponent<Collider2D>();
            int layer = DamageLayer;
            if (layer >= 0)
                gameObject.layer = layer;

            health = GetEntityComponent<HealthComponent>();
            armRenderers = CacheBodyPartRenderers(lostArmParts);
            headRenderers = CacheBodyPartRenderers(lostHeadParts);
            bodySortingGroup = Visual != null ? Visual.MotionRoot.GetComponent<SortingGroup>() : GetComponent<SortingGroup>();
            if (bodySortingGroup == null)
                bodySortingGroup = GetComponentInChildren<SortingGroup>(true);

            CacheBodyPartGround();
            UpdateBodyVisual();
        }

        private void CacheBodyPartGround()
        {
            float minWorldY = float.PositiveInfinity;
            if (bodyPartGroundFeet != null)
            {
                for (int i = 0; i < bodyPartGroundFeet.Length; i++)
                {
                    SpriteRenderer sr = bodyPartGroundFeet[i];
                    if (!ZombieBodyPart.CanCapture(sr)) continue;
                    float bottom = SpriteContactGeometry.GetBottom(sr, SpriteContactGeometry.GetVertices(sr.sprite));
                    if (bottom < minWorldY) minWorldY = bottom;
                }
            }
            bodyPartGroundHeight = float.IsInfinity(minWorldY)
                ? bodyPartGroundOffset
                : transform.InverseTransformPoint(new Vector3(transform.position.x, minWorldY, transform.position.z)).y;
        }

        private static SpriteRenderer[] CacheBodyPartRenderers(GameObject[] parts)
        {
            if (parts == null || parts.Length == 0) return null;
            HashSet<SpriteRenderer> set = new HashSet<SpriteRenderer>();
            List<SpriteRenderer> list = new List<SpriteRenderer>();
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                SpriteRenderer[] children = parts[i].GetComponentsInChildren<SpriteRenderer>(true);
                for (int j = 0; j < children.Length; j++)
                {
                    if (children[j] != null && set.Add(children[j]))
                        list.Add(children[j]);
                }
            }
            return list.ToArray();
        }

        public void InitHealth()
        {
            board?.healthDisplay?.Register(this);
        }

        public void Die(ZombieDeathReason reason)
        {
            DeathReason = reason;
            Die();
        }

        public void FinishDeath()
        {
            Destroy(gameObject);
        }

        private void HideBodyParts(GameObject[] parts)
        {
            if (parts == null) return;
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] != null)
                    parts[i].SetActive(false);
            }
        }

        protected override void OnDeath()
        {
            IgnoresGroundMines = false;
            if (TryGetEntityComponent(out EatComponent eat))
                eat.ClearContacts();

            if (board != null)
            {
                board.zombies.Remove(this);
                board.healthDisplay?.Unregister(this, true);
            }

            if (TryGetEntityComponent(out MovementComponent movement))
            {
                movement.rb = movement.rb != null ? movement.rb : GetComponent<Rigidbody2D>();
                if (movement.rb != null) movement.rb.velocity = Vector2.zero;
            }

            if (DeathReason == ZombieDeathReason.Ash || DeathReason == ZombieDeathReason.InstantDisappear)
            {
                if (DeathReason == ZombieDeathReason.Ash)
                    ParticleManager.Instance?.CreateParticle(board, ParticleType.ZombieAsh, theRow, transform.position);
                Destroy(gameObject);
                return;
            }

            if (TryGetEntityComponent(out ArmorComponent armor) && armor.CurrentArmor > 0f)
                armor.AbsorbDamage(armor.CurrentArmor, true);

            if (heldItem != null)
                heldItem.SetActive(false);

            Animator anim = Animator;
            if (anim != null && anim.runtimeAnimatorController != null && anim.isActiveAndEnabled)
            {
                bool hasInWater = false;
                bool inWater = false;
                foreach (AnimatorControllerParameter p in anim.parameters)
                {
                    if (p.name == "Moving" || p.name == "Attacking")
                        anim.SetBool(p.nameHash, false);
                    else if (p.name == "Dead")
                        anim.SetBool(p.nameHash, true);
                    else if (p.name == "InWater")
                    {
                        hasInWater = true;
                        inWater = anim.GetBool(p.nameHash);
                    }
                    else if (p.name == "Speed" && restoreAnimationEvents)
                        anim.speed = Mathf.Max(1f, anim.speed);
                }

                if (restoreAnimationEvents)
                    anim.fireEvents = true;

                if (!deathDestroyQueued)
                {
                    deathDestroyQueued = true;
                    string dieClipName = (hasInWater && inWater) ? "water_die" : "die";
                    float delay = Mathf.Max(0.1f, deathFallbackDelay);
                    foreach (AnimationClip clip in anim.runtimeAnimatorController.animationClips)
                    {
                        if (clip != null && clip.name == dieClipName)
                        {
                            float spd = Mathf.Abs(anim.speed);
                            delay = clip.length / (spd > 0.0001f ? spd : 1f) + 1f;
                            break;
                        }
                    }
                    Destroy(gameObject, delay);
                }
            }
            else if (!deathDestroyQueued)
            {
                deathDestroyQueued = true;
                Destroy(gameObject, Mathf.Max(0.1f, deathFallbackDelay));
            }
        }

        private void OnDestroy()
        {
            if (board != null)
            {
                board.zombies.Remove(this);
                board.healthDisplay?.Unregister(this, true);
            }
        }

        private void OnDisable()
        {
            if (TryGetEntityComponent(out EatComponent eat))
                eat.ClearContacts();
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (TryGetEntityComponent(out EatComponent eat))
                eat.TrackCollider(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (TryGetEntityComponent(out EatComponent eat))
                eat.UntrackCollider(other);
        }

        internal void SpawnBodyPart(SpriteRenderer[] renderers, bool playLimbsPop = true)
        {
            if (renderers == null || renderers.Length == 0 || board == null) return;

            bool anyValid = false;
            Bounds combined = default;
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (!ZombieBodyPart.CanCapture(sr)) continue;
                if (!anyValid)
                {
                    combined = sr.bounds;
                    anyValid = true;
                }
                else
                {
                    combined.Encapsulate(sr.bounds);
                }
            }
            if (!anyValid) return;

            Particle particle = ParticleManager.Instance?.CreateParticle(board, ParticleType.ZombieBodyPart, theRow, combined.center);
            if (particle is ZombieBodyPart bodyPart)
            {
                float groundY = transform.TransformPoint(0f, bodyPartGroundHeight, 0f).y;
                bodyPart.Capture(renderers, groundY, bodySortingGroup);
                if (playLimbsPop)
                    GameAPP.audioManager?.PlaySound(SoundType.LimbsPop, 0.5f);
            }
        }

        public void UpdateBodyVisual()
        {
            if (health == null)
                health = GetEntityComponent<HealthComponent>();
            if (health == null) return;

            ArmorComponent armor = GetEntityComponent<ArmorComponent>();
            float healthRatio = health.maxHealth > 0f ? health.Health : 0f;

            if (!HasLostArm && (armor == null || armor.CurrentArmor <= 0f) && healthRatio < (health.maxHealth * 2f) / 3f)
            {
                HasLostArm = true;
                SpawnBodyPart(armRenderers, true);
                HideBodyParts(lostArmParts);
                if (damagedArmRenderer != null && damagedArmRenderer.transform.childCount > 0)
                {
                    damagedArmRenderer.enabled = false;
                    damagedArmRenderer.transform.GetChild(0).gameObject.SetActive(true);
                }
            }

            if (!HasLostHead && healthRatio < health.maxHealth / 3f)
            {
                HasLostHead = true;
                if (armor != null && armor.CurrentArmor > 0f)
                    armor.AbsorbDamage(armor.CurrentArmor, true);

                if (!dying)
                {
                    Animator anim = Animator;
                    if (anim != null && anim.fireEvents)
                    {
                        restoreAnimationEvents = true;
                        anim.fireEvents = false;
                    }
                    if (TryGetEntityComponent(out EatComponent eat))
                        eat.OnHeadLost();
                }

                SpawnBodyPart(headRenderers, true);
                HideBodyParts(lostHeadParts);
                Notice(NoticeType.ZombieLostHead);
            }
        }
    }
}
