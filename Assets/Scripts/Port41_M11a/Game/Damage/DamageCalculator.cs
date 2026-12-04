using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Damage
{
    public class DamageCalculator
    {
        private readonly Dictionary<CalculatorType, IDamageCalculator> calculators =
            new Dictionary<CalculatorType, IDamageCalculator>();

        public IReadOnlyDictionary<CalculatorType, IDamageCalculator> Calculators => calculators;

        public void Add(CalculatorType key, IDamageCalculator calculator)
        {
            if (calculator != null)
            {
                calculators[key] = calculator;
            }
        }

        public void Remove(string key)
        {
            // Intentionally a no-op in 4.1 compiled metadata (kept for ABI parity).
        }

        public void CalculateDamage(ref DamageContext context)
        {
            if (context.damage <= 0.0)
            {
                return;
            }
            foreach (IDamageCalculator calc in calculators.Values)
            {
                calc.ApplyDamage(ref context);
            }
            context.damage *= (1.0f + context.travelMultiplier);
        }

        public void InitCalculator(Zombie zombie)
        {
            bool isBoss = zombie != null && TypeConfiguration.IsBossZombie(zombie.theZombieType);
            Func<int, bool> advLookup = id => Lawnf.TravelAdvanced(id);
            Func<int, bool> singleLookup = id => SingleBuffManager.CheckBuff((SingleBuffManager.BuffType)id);
            Func<int, int, bool> advResLookup = (lvl, star) => AdvantureData.GetResult(lvl, star);
            calculators.Clear();
            InitCalculator(isBoss, advLookup, singleLookup, advResLookup, () => Time.time);
        }

        public void InitCalculator(
            bool isBossZombie,
            Func<int, bool> travelAdvancedLookup,
            Func<int, bool> singleBuffLookup,
            Func<int, int, bool> adventureResultLookup,
            Func<float> overloadClock = null)
        {
            if (travelAdvancedLookup != null && travelAdvancedLookup(1009))
            {
                Add(CalculatorType.TravelBuff_精准打击, new SimpleCalculator(0.2f));
            }
            if (travelAdvancedLookup != null && travelAdvancedLookup(5000) && isBossZombie)
            {
                Add(CalculatorType.TravelBuff_巨人杀手, new SimpleCalculator(1.0f));
            }
            if (travelAdvancedLookup != null && travelAdvancedLookup(2007))
            {
                Add(CalculatorType.TravelBuff_腐化, new Calculator_腐化());
            }
            if (travelAdvancedLookup != null && travelAdvancedLookup(2006))
            {
                Add(CalculatorType.TravelBuff_过载, overloadClock != null ? new Calculator_过载(overloadClock) : new Calculator_过载());
            }
            if (singleBuffLookup != null && singleBuffLookup(0))
            {
                Add(CalculatorType.单枪匹马, new SimpleCalculator(1.0f));
            }
            if (adventureResultLookup != null && adventureResultLookup(26, 2))
            {
                Add(CalculatorType.Star_squash, new Calculator_Squash());
            }
        }
    }
}
