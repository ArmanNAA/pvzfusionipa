using UnityEngine;

public class IcePuff : PeaSmallPuff
{
    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        Transform muzzle = transform.Find("Shoot") ?? transform;
        Vector3 position = muzzle.position;
        GameObject shot = CreateBullet.Instance.SetBullet(position.x + 0.3f, position.y, thePlantRow,
            (int)CreateBullet.BulletType.IceSpark_small, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(68);
        return bullet;
    }
}
