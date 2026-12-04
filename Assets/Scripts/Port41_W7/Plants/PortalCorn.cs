using System.Collections.Generic;
using UnityEngine;

public class PortalCorn : Cornpult
{
    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        return FirePortalCorn(GetBulletType(), attackDamage, altOffsetY);
    }

    private GameObject FirePortalCorn(int type, int damage, int altOffsetY)
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;
        Transform muzzle = Port41BulletHelper.FindChildRecursive(transform, "Cornpult_kernal");
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, muzzle,
            new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        Zombie tz = FindNearestZombieInRange(14f, false) ?? FindNearestZombieInRange(16f, true);
        GameObject targetGo = tz != null ? tz.gameObject : null;
        GameObject shot = Port41BulletHelper.SpawnLobbedBullet(pos.x, pos.y, thePlantRow,
            targetGo, type, damage, 1.8f, 1f);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }

    protected override int GetBulletType() => 119;
    protected override int GetBulletType2() => 120;

    protected override GameObject FireShot() => FirePortBullet();

    public override GameObject AnimShoot2() => FirePortalCorn(GetBulletType2(), GetButterDamage(), 0);

    public virtual void SetShoot()
    {
        // The animation events own the two projectile paths.
    }
}
