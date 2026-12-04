using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace NewPVZ
{
    public class BulletPoolManager
    {
        private readonly Board board;
        public Dictionary<BulletType, ObjectPool<BulletEntity>> pools = new Dictionary<BulletType, ObjectPool<BulletEntity>>();

        public BulletPoolManager(Board board)
        {
            this.board = board;
            if (EntityManager.Instance?.bulletPrefabs == null) return;
            foreach (KeyValuePair<BulletType, GameObject> item in EntityManager.Instance.bulletPrefabs)
            {
                BulletType bType = item.Key;
                pools[bType] = new ObjectPool<BulletEntity>(
                    () => CreateBullet(bType),
                    GetBullet,
                    ReleaseBullet,
                    DestoryBullet,
                    false,
                    16,
                    256);
            }
        }

        private BulletEntity CreateBullet(BulletType theBulletType)
        {
            if (EntityManager.Instance?.bulletPrefabs == null ||
                !EntityManager.Instance.bulletPrefabs.TryGetValue(theBulletType, out GameObject prefab) ||
                prefab == null)
                return null;

            GameObject go = Object.Instantiate(prefab, board != null ? board.transform : null);
            BulletEntity bullet = go.GetComponent<BulletEntity>();
            if (bullet != null)
            {
                bullet.AddEntityComponent(new MovementComponent());
                bullet.AddEntityComponent(new DamageComponent());
            }
            return bullet;
        }

        private void GetBullet(BulletEntity obj)
        {
            if (obj == null) return;
            MovementComponent move = obj.GetEntityComponent<MovementComponent>();
            if (move != null && obj.rb != null)
                move.rb = obj.rb;
            obj.gameObject.SetActive(true);
        }

        private void ReleaseBullet(BulletEntity obj)
        {
            if (obj == null) return;
            obj.gameObject.SetActive(false);
            if (obj.rb != null)
            {
                obj.rb.velocity = Vector2.zero;
                obj.rb.angularVelocity = 0f;
            }
        }

        private void DestoryBullet(BulletEntity obj)
        {
            if (obj != null)
                Object.Destroy(obj.gameObject);
        }
    }
}
