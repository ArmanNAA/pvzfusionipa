using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace NewPVZ
{
    [System.Serializable]
    public class HealthComponent : EntityComponent
    {
        [FormerlySerializedAs("health")]
        [InspectorName("Health")]
        [SerializeField]
        private float currentHealth;

        public float MaxHealth { get; private set; }
        public float maxHealth => MaxHealth;
        internal FirstArmorComponent FirstArmor { get; private set; }
        internal SecondArmorComponent SecondArmor { get; private set; }
        public bool unbreakable;

        internal event Action<float> Damaged;
        internal event Action Changed;

        public override string Name => "生命组件";

        public float Health
        {
            get => currentHealth;
            set
            {
                if (!currentHealth.Equals(value))
                {
                    currentHealth = value;
                    Changed?.Invoke();
                }
            }
        }

        public bool isDead => currentHealth <= 0f || (Entity != null && Entity.IsDead);

        public float TotalHealth =>
            currentHealth
            + (FirstArmor != null ? FirstArmor.Health : 0f)
            + (SecondArmor != null ? SecondArmor.Health : 0f);

        public bool FirstArmorActive => FirstArmor != null && FirstArmor.Health > 0f;
        public bool SecondArmorActive => SecondArmor != null && SecondArmor.Health > 0f;

        public override void InitComponent()
        {
            MaxHealth = Mathf.Max(0f, currentHealth);
            RefreshArmor();
        }

        public void RefreshArmor()
        {
            if (Entity == null) return;
            FirstArmor = Entity.GetEntityComponent<FirstArmorComponent>();
            SecondArmor = Entity.GetEntityComponent<SecondArmorComponent>();
        }

        public override void OnUpdate(float dt)
        {
            if (Entity is ZombieEntity zombie && zombie.HasLostHead && !zombie.IsDead && zombie.isActiveAndEnabled && dt > 0f && Health > 0f)
            {
                Health = Mathf.Max(0f, Health - MaxHealth * 0.1f * dt);
                if (Health <= 0f)
                    zombie.Die();
            }
        }

        public void TakeDamage(float value, ZombieDeathReason deathReason = ZombieDeathReason.Normal, ShieldDamageMode shieldDamage = ShieldDamageMode.Block, bool overFlow = true)
        {
            if (value <= 0f || Health <= 0f || Entity == null || Entity.IsDead || unbreakable)
                return;

            Entity.FlashOnce();
            float remaining = value;

            if (SecondArmor != null && shieldDamage != ShieldDamageMode.Bypass)
            {
                float afterSecond = SecondArmor.AbsorbDamage(remaining, overFlow);
                if (shieldDamage == ShieldDamageMode.Block)
                    remaining = afterSecond;
            }

            if (FirstArmor != null)
            {
                remaining = FirstArmor.AbsorbDamage(remaining, overFlow);
            }

            if (remaining <= 0f)
            {
                if (SecondArmor != null && SecondArmor.Health <= 0f && Entity is ZombieEntity z)
                    z.UpdateBodyVisual();
                return;
            }

            float prev = Health;
            Health = Mathf.Max(0f, prev - remaining);
            float lost = prev - Health;

            if (Health > 0f || deathReason == ZombieDeathReason.Normal)
                UpdateZombieBodyVisual();

            Entity.Notice(NoticeType.TakeDamage);
            Damaged?.Invoke(lost);

            if (Health <= 0f)
            {
                if (Entity is ZombieEntity zombie)
                    zombie.Die(deathReason);
                else
                    Entity.Die();
            }
        }

        public void Recover(float value)
        {
            float prev = Health;
            Health = Mathf.Min(prev + value, MaxHealth);
            if (Entity is ZombieEntity zombie)
                zombie.UpdateBodyVisual();

            if (Entity != null)
            {
                Entity.Notice(NoticeType.Recover);
                Vector3 pos = Entity.transform.position + UnityEngine.Random.insideUnitSphere * 0.7f;
                ParticleManager.Instance?.CreateParticle(Entity.board, ParticleType.Health, Entity.theRow, pos);
            }
        }

        private void UpdateZombieBodyVisual()
        {
            if (Entity is ZombieEntity zombie)
                zombie.UpdateBodyVisual();
        }
    }
}
