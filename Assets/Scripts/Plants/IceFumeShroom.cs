public class IceFumeShroom : FumeShroom
{
    protected override void DamageFumeTarget(Zombie target)
    {
        target.TakeSourcedDamage(DamageType.IceAll, attackDamage, (MixData.PlantType)thePlantType);
        target.AddfreezeLevel(5);
    }

    protected override Bullet Shoot1()
    {
        ShootFumes(30);
        return null;
    }
}
