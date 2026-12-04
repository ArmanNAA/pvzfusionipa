using UnityEngine;

public class StarPea : Shooter
{
    protected override GameObject FireShot()
    {
        if (board == null)
            return null;

        Vector3 muzzle = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.45f, 0.35f, 0f));
        int damage = attackDamage;
        GameObject shot = Port41BulletHelper.SpawnBullet(muzzle.x, muzzle.y, thePlantRow, 227, 0, damage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet))
            return shot;

        bullet.Damage = damage;
        bullet.parentPlant = gameObject;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return shot;
    }
}
