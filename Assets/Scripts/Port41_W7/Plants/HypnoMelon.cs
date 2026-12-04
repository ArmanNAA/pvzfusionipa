using UnityEngine;

public class HypnoMelon : Thrower
{

    protected override int GetBulletType() => 158;

    protected override GameObject FireShot()
    {
        if (board == null)
            return null;

        Vector3 muzzle = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.35f, 0.75f, 0f));
        int damage = attackDamage;
        GameObject shot = Port41BulletHelper.SpawnLobbedBullet(muzzle.x, muzzle.y, thePlantRow,
            SearchZombie(), GetBulletType(), damage, 1.6f, flightTime > 0f ? flightTime : 1.5f);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }
}
