using UnityEngine;

public class JalaCorn : Cornpult
{
    protected override int GetBulletType() => 220;

    protected override int GetBulletType2() => 221;

    protected override int GetButterDamage() => attackDamage + 20;

    public override GameObject AnimShoot2()
    {
        GameObject shot = base.AnimShoot2();
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = GetButterDamage();
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        return shot;
    }
}
