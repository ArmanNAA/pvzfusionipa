using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public class ShootComponent : EntityComponent
    {
        private Transform shoot;
        private ProximityFireRateComponent proximity;

        public SoundType shootSound = SoundType.Shoot;
        public BulletType bulletType;
        public float shootDamage = 20f;
        public float speedMultiplier = 1f;
        public float shootInterval = 1.5f;
        public float shootTimer;
        public float bulletSpeed = 6f;
        public bool manualCooldown;

        [Header("Shoot2")]
        public BulletType bulletType2;
        public float damageMultiplier = 1f;

        public Transform Shoot => shoot;
        public override string Name => "射击组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            Entity.RegisterNotice(NoticeType.AnimShoot, this);
            Entity.RegisterNotice(NoticeType.AnimShoot2, this);
            if (Entity.Visual != null)
                shoot = Entity.Visual.Shoot;
            proximity = Entity.GetEntityComponent<ProximityFireRateComponent>();
            speedMultiplier = Entity.Speed * (speedMultiplier > 0f ? speedMultiplier : 1f);

            shootTimer = manualCooldown ? 0f : Random.Range(0.1f, 0.5f) * shootInterval;
        }

        public override void OnUpdate(float dt)
        {
            if (!enabled || manualCooldown || Entity == null)
                return;

            float rate = proximity != null ? proximity.GetCooldownRate(shootInterval) : speedMultiplier;
            shootTimer -= rate * dt;
            if (shootTimer <= 0f)
            {
                shootTimer = proximity != null ? Mathf.Max(0f, shootInterval + shootTimer) : shootInterval;
                Entity.Notice(NoticeType.ReadyToShoot);
            }
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (noticeType == NoticeType.AnimShoot)
                AnimShoot();
            else if (noticeType == NoticeType.AnimShoot2)
                AnimShoot2();
        }

        private void AnimShoot()
        {
            if (shoot == null)
            {
                Debug.LogWarning("shoot为空");
                return;
            }
            GameAPP.audioManager?.PlaySound(shootSound, 0.5f);
            if (EntityManager.Instance == null || Entity == null) return;

            BulletEntity bullet = EntityManager.Instance.CreateBullet(Entity.board, bulletType, Entity.theRow, shoot.position);
            if (bullet != null)
            {
                DamageComponent dmg = bullet.GetEntityComponent<DamageComponent>();
                if (dmg != null) dmg.attackDamage = shootDamage;
                bullet.Launch(Vector2.right * bulletSpeed);
            }
        }

        private void AnimShoot2()
        {
            if (shoot == null)
            {
                Debug.LogWarning("shoot为空");
                return;
            }
            GameAPP.audioManager?.PlaySound(shootSound, 0.5f);
            if (EntityManager.Instance == null || Entity == null) return;

            BulletEntity bullet = EntityManager.Instance.CreateBullet(Entity.board, bulletType2, Entity.theRow, shoot.position);
            if (bullet != null)
            {
                DamageComponent dmg = bullet.GetEntityComponent<DamageComponent>();
                if (dmg != null) dmg.attackDamage = shootDamage * damageMultiplier;
                bullet.Launch(Vector2.right * bulletSpeed);
            }
        }
    }
}
