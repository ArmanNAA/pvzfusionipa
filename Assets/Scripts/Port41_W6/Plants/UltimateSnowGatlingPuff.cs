using System.Collections.Generic;
using UnityEngine;

public class UltimateSnowGatlingPuff : Shooter
{
    private bool iceSparkUpgrade;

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

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        return FireGatlingPuffShot(GetGatlingPuffBulletType(), attackDamage, false, altOffsetY);
    }

    protected virtual string GatlingPuffMuzzleName => "outmouth";

    protected virtual int GetGatlingPuffBulletType()
    {
        CheckBuff();
        return iceSparkUpgrade ? 218 : 18;
    }

    protected GameObject FireGatlingPuffShot(int type, int? damage, bool accelerated, int altOffsetY = 0)
    {
        if (board == null || GameAPP.theGameStatus != 0 || CreateBullet.Instance == null)
            return null;

        Transform muzzle = Port41BulletHelper.FindChildRecursive(transform, GatlingPuffMuzzleName);
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, muzzle,
            new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, thePlantRow,
            type, (int)BulletMoveWay.MoveRight);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            if (damage.HasValue)
                bullet.Damage = damage.Value;
            if (accelerated)
                bullet.StraightSpeed *= 2f;
            bullet.fromType = (MixData.PlantType)thePlantType;
            GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        }
        return shot;
    }

    protected override GameObject FireShot() => FirePortBullet();

    public virtual void AnimShoot2() => Shoot2();

    public virtual void CheckBuff() => iceSparkUpgrade = HasIceSparkUpgrade();

    private bool HasIceSparkUpgrade()
    {
        if (!Lawnf.TravelAdvanced(3008)) return false;
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (plant != null && plant.thePlantType == (int)MixData.PlantType.UltimateMelonPuff)
                return true;
        }
        return false;
    }

    public new virtual void Shoot2()
    {
        CheckBuff();
        FireGatlingPuffShot(iceSparkUpgrade ? 217 : 208, attackDamage * 12, true);
    }
}
