using UnityEngine;

public class MagnetCactus : Cactus
{
    protected override int GetBulletType()
    {
        return 47;
    }

    public override GameObject Shoot1()
    {
        return FireMagneticSpike(transform.Find("Shoot"), BulletMoveWay.MoveRight);
    }

    public override GameObject Shoot2()
    {
        return FireMagneticSpike(transform.Find("Shoot2"), BulletMoveWay.Fly);
    }

    private GameObject FireMagneticSpike(Transform muzzle, BulletMoveWay movement)
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        int bulletType = GetBulletType();
        if (GameAPP.bulletPrefab[bulletType] == null) return null;
        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(0.45f, 0.35f, 0f));
        GameObject shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow,
            bulletType, (int)movement, attackDamage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return shot;
    }
}
