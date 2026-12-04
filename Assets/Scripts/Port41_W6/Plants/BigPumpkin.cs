public class BigPumpkin : JackboxPumpkin
{
    public override void TakeDamage(int damage, int damageType)
    {
        if ((DamageType)damageType == DamageType.JackboxExplode)
            Recover(thePlantMaxHealth);
        else
            base.TakeDamage(damage, damageType);
    }
}
