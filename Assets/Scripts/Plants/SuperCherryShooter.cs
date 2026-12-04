using UnityEngine;

public class SuperCherryShooter : Shooter
{
    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        Transform muzzle = transform.Find("Shoot") ?? transform;
        Vector3 position = muzzle.position;
        GameObject shot = CreateBullet.Instance.SetBullet(position.x, position.y, thePlantRow,
            (int)CreateBullet.BulletType.SuperCherry, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5));
        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_究樱诅咒))
            bullet.Damage /= 2;
        return bullet;
    }
}
