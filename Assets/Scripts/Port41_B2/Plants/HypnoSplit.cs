using UnityEngine;

public class HypnoSplit : SplitPea
{
    private const int ProjectileType = 153;

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    public override GameObject AnimShoot2() => Shoot2()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        Bullet rear = ShootRear();
        RecordSource(ShootForward(ProjectileType, attackDamage));
        return rear;
    }

    protected override Bullet Shoot2()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;
        return ShootRear();
    }

    private Bullet ShootRear() => RecordSource(ShootBackward(ProjectileType, attackDamage));

    private Bullet RecordSource(GameObject shot)
    {
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        return bullet;
    }
}
