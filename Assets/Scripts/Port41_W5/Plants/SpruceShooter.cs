using System.Collections.Generic;
using UnityEngine;

public class SpruceShooter : Shooter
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
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected virtual int SpruceBulletType => 127;

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        return FireSpruceBolt(SpruceBulletType, altOffsetY);
    }

    protected GameObject FireSpruceBolt(int bulletType, int altOffsetY = 0)
    {
        const float muzzleOffset = 0.1f;
        if (board == null || !GameAPP.bulletPrefab.TryGetValue(bulletType, out _)) return null;

        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, transform.Find("shoot"),
            new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        position.x += muzzleOffset;
        GameObject shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, bulletType,
            (int)BulletMoveWay.MoveRight, attackDamage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var projectile)) return shot;

        projectile.Damage = attackDamage;
        projectile.parentPlant = gameObject;
        projectile.fromType = (MixData.PlantType)thePlantType;
        projectile.StraightSpeed = 12f;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return shot;
    }

    protected override GameObject FireShot() => FirePortBullet();

    public virtual void Shoot1() { FirePortBullet(); }
}
