using System.Collections.Generic;
using UnityEngine;

public class IceCorn : Cornpult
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
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null) return null;
        Transform shootTr = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 position = shootTr != null ? shootTr.position
            : transform.position + new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f);
        int damage = attackDamage;
        GameObject shot = Port41BulletHelper.SpawnLobbedBullet(position.x, position.y, thePlantRow,
            SearchZombie(), GetBulletType(), damage, 1.8f, 0.75f);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.fromType = (MixData.PlantType)thePlantType;
            bullet.parentPlant = gameObject;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }

    protected override int GetBulletType() => 201;

    protected override int GetBulletType2() => 202;

    protected override GameObject FireShot() => FirePortBullet();

    public override GameObject AnimShoot2()
    {
        GameObject shot = base.AnimShoot2();
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
            bullet.fromType = (MixData.PlantType)thePlantType;
        return shot;
    }
}
