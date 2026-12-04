using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class HealWhileChewingComponent : EntityComponent
    {
        [Min(0f)]
        public float healthPerSecond;

        private HealthComponent health;
        private int processedSeconds;

        public override string Name => "咀嚼回血组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            Entity.TryGetEntityComponent(out health);
            if (Entity.TryGetEntityComponent(out ChomperComponent chomper) && chomper != null)
            {
                chomper.ChewingStarted += StartChewing;
                chomper.ChewingUpdated += Recover;
            }
        }

        private void StartChewing()
        {
            processedSeconds = 0;
        }

        private void Recover(float elapsed)
        {
            int sec = Mathf.FloorToInt(elapsed);
            if (sec <= processedSeconds || health == null) return;
            int delta = sec - processedSeconds;
            processedSeconds = sec;
            health.Recover(healthPerSecond * delta);
        }
    }
}
