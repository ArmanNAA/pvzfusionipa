using UnityEngine;

public class CactusCaltrop : Caltrop
{
    protected override bool SearchUniqueZombie(Zombie zombie)
    {
        return base.SearchUniqueZombie(zombie) || (Bullet_cactus.IsFlying(zombie) && !zombie.isMindControlled
            && !zombie.IsAwaitingVisibleEntrance);
    }

    protected override void AnimAttack()
    {
        base.AnimAttack();
        if (board == null) return;

        Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
        for (int angle = 60; angle <= 120; angle += 30)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
            GameObject projectile = Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y, thePlantRow,
                direction, 37, attackDamage, rotateRoot: true);
            if (projectile != null && projectile.TryGetComponent<Bullet_cactus>(out var bullet))
            {
                bullet.parentPlant = gameObject;
                bullet.fromType = (MixData.PlantType)thePlantType;
                bullet.FreeAim = true;
            }
        }
    }
}
