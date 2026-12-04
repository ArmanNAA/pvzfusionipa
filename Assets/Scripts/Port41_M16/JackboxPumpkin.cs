public class JackboxPumpkin : MagnetPumpkin
{
    public override void TakeDamage(int damage, int damageType)
    {
        if ((DamageType)damageType != DamageType.JackboxExplode)
            base.TakeDamage(damage);
    }

    public virtual void TakeDamage(int damage, IDamageMaker damageFrom, DamageType damageType = DamageType.Normal,
        MixData.PlantType reportType = (MixData.PlantType)(-1), bool fix = false)
    {
        TakeDamage(damage, (int)damageType);
    }
}
