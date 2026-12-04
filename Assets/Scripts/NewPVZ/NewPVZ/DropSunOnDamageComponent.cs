using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class DropSunOnDamageComponent : EntityComponent
    {
        [Min(1f)]
        public float healthPerSun = 100f;
        [Min(1)]
        public int sunValue = 25;

        private ProduceComponent producer;
        private float accumulatedLoss;

        public override string Name => "受击产阳光组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            Entity.TryGetEntityComponent(out producer);
            if (Entity.TryGetEntityComponent(out HealthComponent health) && health != null)
                health.Damaged += DropSun;
        }

        private void DropSun(float lostHealth)
        {
            if (lostHealth <= 0f || healthPerSun <= 0f || producer == null)
                return;

            accumulatedLoss += lostHealth;
            int count = Mathf.FloorToInt(accumulatedLoss / healthPerSun);
            if (count > 0)
            {
                accumulatedLoss -= count * healthPerSun;
                producer.Produce(count, sunValue);
            }
        }
    }
}
