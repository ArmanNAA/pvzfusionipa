using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public class SuperShootingComponent : EntityComponent
    {
        [Min(0f)]
        public float shootingDuring;
        [Range(0f, 1f)]
        public float pussiblily;

        private float shootTimer;
        private ShootComponent shootComponent;

        public override string Name => "超级射击组件";

        public override void InitComponent()
        {
            Entity?.RegisterNotice(NoticeType.AnimShoot, this);
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (noticeType != NoticeType.AnimShoot || Entity == null)
                return;

            if (Random.value <= pussiblily)
            {
                shootComponent = Entity.GetEntityComponent<ShootComponent>();
                shootTimer = shootingDuring;
                Animator anim = Entity.Animator;
                if (anim != null)
                    anim.SetBool("shooting", true);
            }
        }

        public override void OnUpdate(float dt)
        {
            if (shootTimer <= 0f) return;

            shootTimer = Mathf.Max(0f, shootTimer - dt);
            if (shootTimer == 0f && Entity != null)
            {
                Animator anim = Entity.Animator;
                if (anim != null)
                {
                    anim.SetBool("shooting", false);
                    anim.ResetTrigger("shoot");
                }
            }
        }

        public override void OnFixedUpdate(float dt)
        {
            if (shootTimer <= 0f || Entity == null || shootComponent == null || shootComponent.Shoot == null || EntityManager.Instance == null)
                return;

            Vector3 origin = shootComponent.Shoot.position;
            Vector3 spawnPos = new Vector3(
                origin.x + Random.Range(-0.1f, 0.1f),
                origin.y + Random.Range(-0.1f, 0.1f),
                origin.z);

            BulletEntity bullet = EntityManager.Instance.CreateBullet(Entity.board, shootComponent.bulletType, Entity.theRow, spawnPos);
            if (bullet != null)
            {
                DamageComponent dmg = bullet.GetEntityComponent<DamageComponent>();
                if (dmg != null) dmg.attackDamage = shootComponent.shootDamage;

                float speed = shootComponent.bulletSpeed * 2f;
                bullet.Launch(Vector2.right * speed);
                bullet.Acceleration(new Vector2(0f, Random.Range(-1f, 1f) * speed * 0.3f));
                GameAPP.audioManager?.PlaySound(shootComponent.shootSound, 0.5f);
            }
        }
    }
}
