using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public class ProduceComponent : EntityComponent
    {
        private const float peakBrightness = 4f;
        private const float brightnessSpeed = 5f;

        private Transform producePoint;
        private ChomperComponent chomper;
        private float brightness;
        private bool isBrightening;

        public int produceCount = 1;
        public int produceCost = 25;
        [Min(1)]
        public int chewProduceMultiplier = 1;
        public float speedMultiplier = 1f;
        public float produceInterval = 25f;
        public float produceTimer;

        public override string Name => "生产组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            if (Entity.Visual != null)
                producePoint = Entity.Visual.ProducePoint;
            Entity.TryGetEntityComponent(out chomper);
            if (produceTimer <= 0f)
                produceTimer = Random.Range(0.2f, 0.3f) * produceInterval;
        }

        public override void OnUpdate(float dt)
        {
            if (Entity == null) return;

            float rate = Mathf.Max(0f, speedMultiplier);
            if (chomper != null && chomper.IsChewing)
                rate *= Mathf.Max(1, chewProduceMultiplier);

            produceTimer -= dt * rate;
            if (!isBrightening && produceTimer <= 0.8f)
                isBrightening = true;

            if (isBrightening)
            {
                brightness = Mathf.MoveTowards(brightness, peakBrightness, brightnessSpeed * dt);
                Entity.SetProductionBrightness(brightness);
                if (produceTimer <= 0f)
                {
                    Produce(produceCount, produceCost);
                    produceTimer = produceInterval;
                    isBrightening = false;
                }
            }
            else if (brightness > 0f)
            {
                brightness = Mathf.MoveTowards(brightness, 0f, brightnessSpeed * dt);
                Entity.SetProductionBrightness(brightness);
            }
        }

        internal void Produce(int count, int sunValue)
        {
            if (Entity == null || ParticleManager.Instance == null || count <= 0)
                return;

            Vector3 pos = producePoint != null ? producePoint.position : Entity.transform.position;
            Camera cam = Entity.board != null ? Entity.board.boardCamera : null;

            for (int i = 0; i < count; i++)
            {
                Particle p = ParticleManager.Instance.CreateParticle(Entity.board, ParticleType.Sun, Entity.theRow, pos);
                if (p is Sun sun)
                    sun.BeginThrow(sunValue, cam);
            }
        }
    }
}
