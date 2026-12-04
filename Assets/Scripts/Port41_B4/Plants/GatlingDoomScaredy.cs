using UnityEngine;

public class GatlingDoomScaredy : ScaredyDoom
{
    protected int doomTimes;
    protected float timer;

    public new virtual GameObject Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        int shotLimit = Lawnf.TravelAdvanced(AdvBuff.核能威慑) ? 4 : 16;
        bool largeShot = doomTimes + 1 >= shotLimit;
        int bulletType = largeShot ? 126 : (int)CreateBullet.BulletType.Doom;
        if (GameAPP.bulletPrefab[bulletType] == null) return null;

        Transform muzzle = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
        if (muzzle != null && muzzle.childCount > 0) muzzle = muzzle.GetChild(0);
        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(0.45f, 0.35f, 0f));
        int damage = largeShot ? attackDamage * 6 : attackDamage;
        GameObject shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, bulletType, 0, damage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.fromType = (MixData.PlantType)thePlantType;
        thePlantAttackInterval = Mathf.Max(0.2f, thePlantAttackInterval - 0.1f);
        doomTimes = largeShot ? 0 : doomTimes + 1;
        if (largeShot && !Lawnf.TravelAdvanced(AdvBuff.枕戈待旦))
            thePlantAttackCountDown = thePlantAttackInterval * 3f;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return shot;
    }

    protected override GameObject FireShot() => Shoot1();
}
