using System.Collections.Generic;
using UnityEngine;

/// <summary>Spawns an explicitly chosen flight component with a registered visual template.</summary>
public static class BulletHelper
{
    public static T Spawn<T>(int registeredTemplateId, Vector3 position, int row, int movement = 0, int damage = -1)
        where T : Bullet
    {
        var board = Board.Instance;
        var factory = CreateBullet.Instance;
        var template = GameAPP.bulletPrefab[registeredTemplateId];
        if (board == null || factory == null || template == null || row < 0 || row >= board.roadNum)
            return null;

        if (template.TryGetComponent<Bullet>(out var authored) && !(authored is T))
            return null;

        var instance = Object.Instantiate(template, position, Quaternion.identity, factory.transform);
        instance.name = template.name;
        if (!instance.TryGetComponent<T>(out var bullet))
            bullet = instance.AddComponent<T>();

        bullet.theBulletType = registeredTemplateId;
        bullet.theBulletRow = row;
        bullet.theMovingWay = movement;
        if (damage >= 0)
            bullet.theBulletDamage = damage;

        factory.SetLayer(row, instance);
        bullet.TrackOnBoard(board);
        return bullet;
    }

    public static readonly List<Bullet> hitBullets = new List<Bullet>();

    private static void HandleTriggerStay2D(Bullet bullet, Collider2D collision)
    {
        if (bullet == null || collision == null || bullet.hasHitTarget || hitBullets.Contains(bullet))
            return;
        if (collision.TryGetComponent<AirProjectile>(out var air) && !bullet.isZombieBullet)
        {
            hitBullets.Add(bullet);
            air.TakeDamage(Mathf.Max(1, bullet.theBulletDamage));
            bullet.Die();
            return;
        }
        if (collision.TryGetComponent<Zombie>(out var zombie) && !bullet.isZombieBullet)
        {
            var mv = new BulletMovement { bullet = bullet };
            if (mv.CanHit(zombie))
            {
                hitBullets.Add(bullet);
                zombie.TakeDamage(0, Mathf.Max(1, bullet.theBulletDamage));
                bullet.Die();
            }
        }
    }
}

public class BulletTriggerHelper : MonoBehaviour
{
    public Bullet bullet;

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (bullet == null) bullet = GetComponent<Bullet>();
        if (bullet == null || collision == null || bullet.hasHitTarget) return;
        if (collision.TryGetComponent<AirProjectile>(out var air) && !bullet.isZombieBullet)
        {
            air.TakeDamage(Mathf.Max(1, bullet.theBulletDamage));
            bullet.Die();
            return;
        }
        if (collision.TryGetComponent<Zombie>(out var zombie) && !bullet.isZombieBullet)
        {
            var mv = new BulletMovement { bullet = bullet };
            if (mv.CanHit(zombie))
            {
                zombie.TakeDamage(0, Mathf.Max(1, bullet.theBulletDamage));
                bullet.Die();
            }
        }
    }
}
