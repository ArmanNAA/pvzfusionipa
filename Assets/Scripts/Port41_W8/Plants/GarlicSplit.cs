using System.Collections.Generic;
using UnityEngine;

public class GarlicSplit : SplitPea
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

    private const int GarlicPeaBullet = 177;

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null) return null;
        return SetShotSource(ShootForward(GarlicPeaBullet, attackDamage));
    }

    protected override GameObject FireShot() => FirePortBullet();

    public override GameObject AnimShoot2()
    {
        if (board == null) return null;
        return SetShotSource(ShootBackward(GarlicPeaBullet, attackDamage));
    }

    protected override Bullet Shoot1() => AnimShoot()?.GetComponent<Bullet>();

    protected override Bullet Shoot2() => AnimShoot2()?.GetComponent<Bullet>();

    private GameObject SetShotSource(GameObject shot)
    {
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
            bullet.fromType = (MixData.PlantType)thePlantType;
        return shot;
    }
}
