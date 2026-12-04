namespace Game.Damage
{
    public class SimpleCalculator : IDamageCalculator
    {
        private readonly float multiplier;

        public SimpleCalculator(float multiplier)
        {
            this.multiplier = multiplier;
        }

        public void ApplyDamage(ref DamageContext context)
        {
            context.travelMultiplier += multiplier;
        }
    }
}
