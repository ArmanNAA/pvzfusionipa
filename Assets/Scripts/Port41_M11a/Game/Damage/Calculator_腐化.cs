namespace Game.Damage
{
    public class Calculator_腐化 : IDamageCalculator
    {
        private int calculatorTime;

        public void ApplyDamage(ref DamageContext context)
        {
            context.travelMultiplier += calculatorTime * 0.05f;
            calculatorTime++;
        }
    }
}
