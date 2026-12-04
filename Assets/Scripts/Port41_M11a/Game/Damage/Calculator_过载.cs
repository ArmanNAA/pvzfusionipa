using System;
using UnityEngine;

namespace Game.Damage
{
    /// <summary>
    /// Exact 4.1 overload buff calculator:
    /// dt = Time.time - lastHitTime;
    /// factor = (dt < 1f ? dt - 1f : Mathf.Log(dt)) + 1f;
    /// travelMultiplier += factor * 9f; lastHitTime = Time.time;
    /// </summary>
    public class Calculator_过载 : IDamageCalculator
    {
        private float time;
        private readonly Func<float> clock;

        public Calculator_过载()
        {
        }

        public Calculator_过载(Func<float> clockOverride)
        {
            clock = clockOverride;
        }

        public void ApplyDamage(ref DamageContext context)
        {
            float now = clock != null ? clock() : Time.time;
            float dt = now - time;
            float factor = (dt < 1f ? dt - 1f : Mathf.Log(dt)) + 1f;
            context.travelMultiplier += factor * 9f;
            time = now;
        }
    }
}
