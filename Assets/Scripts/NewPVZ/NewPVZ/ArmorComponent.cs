using System;
using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public abstract class ArmorComponent : EntityComponent
    {
        [Min(1f)]
        public float maxHealth;
        public SoundType[] bulletHitSounds;
        public bool replaceBulletHitSound;
        [Tooltip("绑定相同 rendererPath 的损伤贴图组件；留空时沿用单防具配置。")]
        public string damageRendererPath;

        private DamageSpriteComponent damageSprite;

        public float Health { get; private set; }
        public float CurrentArmor => Health;
        internal event Action Changed;

        internal bool ReplacesBulletHitSound =>
            replaceBulletHitSound && bulletHitSounds != null && bulletHitSounds.Length > 0;

        public override void InitComponent()
        {
            Health = Mathf.Max(0f, maxHealth);
            if (Entity == null) return;

            damageSprite = Entity.GetEntityComponent<DamageSpriteComponent>();
            if (!string.IsNullOrEmpty(damageRendererPath))
            {
                damageSprite = null;
                if (Entity.components != null)
                {
                    foreach (EntityComponent comp in Entity.components)
                    {
                        if (comp is DamageSpriteComponent dsc && !dsc.useEntityHealth && string.Equals(dsc.rendererPath, damageRendererPath, StringComparison.Ordinal))
                        {
                            damageSprite = dsc;
                            break;
                        }
                    }
                }
            }

            Entity.GetEntityComponent<HealthComponent>()?.RefreshArmor();
        }

        internal float AbsorbDamage(float damage, bool overFlow = true)
        {
            if (Health <= 0f || damage <= 0f)
                return damage;

            float absorbed = Mathf.Min(Health, damage);
            Health -= absorbed;
            Changed?.Invoke();

            if (damageSprite != null)
                damageSprite.ApplyHealth(Health, maxHealth);

            if (Health <= 0f)
            {
                SpriteRenderer sr = damageSprite != null ? damageSprite.TargetRenderer : null;
                if (sr != null)
                {
                    if (Entity is ZombieEntity zombie)
                        zombie.SpawnBodyPart(new[] { sr }, false);
                    sr.enabled = false;
                }
                OnBroken();
            }

            return overFlow ? damage - absorbed : 0f;
        }

        internal void PlayBulletHitSound()
        {
            if (bulletHitSounds != null && bulletHitSounds.Length > 0)
            {
                SoundType sound = bulletHitSounds[UnityEngine.Random.Range(0, bulletHitSounds.Length)];
                GameAPP.audioManager?.PlaySound(sound, 0.5f);
            }
        }

        protected abstract void OnBroken();
    }
}
