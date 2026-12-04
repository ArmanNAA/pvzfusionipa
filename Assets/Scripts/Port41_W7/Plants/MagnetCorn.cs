using UnityEngine;

public class MagnetCorn : Cornpult
{
    protected override int GetBulletType() => 117;

    protected override int GetBulletType2() => 118;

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
