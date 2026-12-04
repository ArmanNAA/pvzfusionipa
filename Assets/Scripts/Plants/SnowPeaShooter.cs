using BulletType = CreateBullet.BulletType;
using UnityEngine;

public class SnowPeaShooter : PeaShooter
{
    private const int IceBeanProjectile = 97;

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override int GetBulletType()
    {
        foreach (Plant plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (plant != null && plant.thePlantType == (int)MixData.PlantType.IceBean)
                return (int)((BulletType)IceBeanProjectile);
        }
        return (int)(BulletType.SnowPea);
    }

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;

        int projectile = (int)GetBulletType();
        if (GameAPP.bulletPrefab[projectile] == null) return null;
        Vector3 position = (transform.Find("Shoot") ?? transform).position;
        GameObject shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, projectile, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(68);
        return bullet;
    }
}
