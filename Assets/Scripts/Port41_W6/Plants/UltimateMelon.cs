using System.Collections.Generic;
using UnityEngine;

public class UltimateMelon : SuperMelon
{
    public bool skin;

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

    protected override int GetBulletType() => skin ? 252 : 72;

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    public virtual void ExtraShoot()
    {
        Zombie tz = ThrowerSearchZombie();
        if (tz == null) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 280);
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("Shoot"), new Vector3(0.4f, 0.4f, 0f));
        for (int i = 0; i < 2; i++)
        {
            var shot = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, thePlantRow,
                tz.gameObject, GetBulletType(), dmg, 2.0f, flightTime);
            ConfigureProjectile(shot);
        }
    }
    public override void OnCreate(int theColumn, int theRow)
    {
        PotEffects.CabbagePotEffect(this);
    }
    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        PotEffects.CabbagePotEffect(this);
    }
    public virtual bool OnStarUp()
    {
        ExtraShoot();
        return true;
    }

    protected override void UniqueEffect(Bullet bullet)
    {
        base.UniqueEffect(bullet);
        if (starUp && bullet is Bullet_ultimateMelon melon && (melon.theBulletType == 72 || melon.theBulletType == 252))
            melon.MarkRaised();
        if (Lawnf.TravelUltimate(12) || Random.Range(0, 100) < 35) ExtraShoot();
    }

    private void ConfigureProjectile(GameObject shot)
    {
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;

        bullet.parentPlant = gameObject;
        bullet.fromType = (MixData.PlantType)thePlantType;
        if (bullet is Bullet_ultimateMelon melon && (melon.theBulletType == 72 || melon.theBulletType == 252))
        {
            melon.p = this.GetExtraState().butterP;
            if (starUp) melon.MarkRaised();
        }
    }
}
