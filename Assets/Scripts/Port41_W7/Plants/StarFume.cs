using System.Collections.Generic;
using UnityEngine;

public class StarFume : Shooter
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
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null || GameAPP.theGameStatus != 0 || CreateBullet.Instance == null)
            return null;

        Transform muzzle = Port41BulletHelper.FindChildRecursive(transform, "FumeShroom_head_1");
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, muzzle,
            new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, thePlantRow,
            193, (int)BulletMoveWay.MoveRight);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
            bullet.StraightSpeed *= 2f;
            GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        }
        return shot;
    }

    protected override GameObject FireShot() => FirePortBullet();

    public virtual void Shoot1() => FirePortBullet();
}
