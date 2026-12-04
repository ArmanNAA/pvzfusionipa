namespace Game.Damage
{
    public interface IDamageCalculator
    {
        void ApplyDamage(ref DamageContext context);
    }
}
