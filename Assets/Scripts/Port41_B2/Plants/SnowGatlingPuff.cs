using UnityEngine;

public class SnowGatlingPuff : IcePuff
{
    public bool skin;

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null) shoot = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;

        int projectile = attributeCountdown == 0f ? (int)CreateBullet.BulletType.IceSpark_small : 183;
        if (GameAPP.bulletPrefab[projectile] == null) return null;
        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.3f, 0.2f, 0f));
        GameObject shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, projectile, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(68);
        return bullet;
    }
}
