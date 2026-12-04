namespace Game.Damage
{
    public class Calculator_Squash : IDamageCalculator
    {
        public void ApplyDamage(ref DamageContext context)
        {
            if (context.damageType == DamageType.Squash)
            {
                context.travelMultiplier += 0.2f;
            }
        }
    }
}
