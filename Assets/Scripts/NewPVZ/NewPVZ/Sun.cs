using UnityEngine;

namespace NewPVZ
{
    public class Sun : Particle
    {
        private enum MotionPhase
        {
            Dropping = 0,
            Throwing = 1,
            Resting = 2,
            Collecting = 3,
        }

        private const float upwardSpeed = 4f;
        private const float gravity = 12f;
        private const float landingDrop = 0.5f;
        private const float groundHold = 0.2f;
        private static readonly float throwDuration = (upwardSpeed * 2f) / gravity;
        private const float collectRate = 5f;
        private const float shrinkRate = 3f;

        [Min(0.01f)]
        public float fallSpeed = 1f;
        private int value;
        private float landingY;
        private Camera sceneCamera;
        private MotionPhase phase;
        private Vector3 throwOrigin;
        private float horizontalSpeed;
        private float phaseTime;

        public bool IsCollecting => phase == MotionPhase.Collecting;

        public void BeginDrop(float y, int amount, Camera camera)
        {
            landingY = y;
            value = amount;
            sceneCamera = camera;
            phase = MotionPhase.Dropping;
            phaseTime = 0f;
        }

        public void BeginThrow(int amount, Camera camera)
        {
            value = amount;
            sceneCamera = camera;
            phase = MotionPhase.Throwing;
            phaseTime = 0f;
            throwOrigin = transform.position;
            horizontalSpeed = Random.Range(-0.8f, 0.8f);
        }

        private void Collect()
        {
            if (IsReleased) return;
            board?.GetSun(value);
            Die();
        }

        public override void OnUpdate(float dt)
        {
            if (IsReleased || !isActiveAndEnabled || board == null || value <= 0 || dt <= 0f)
                return;

            float remaining = dt;

            if (phase == MotionPhase.Dropping)
            {
                Vector3 pos = transform.position;
                float newY = pos.y - Mathf.Max(0.01f, fallSpeed) * remaining;
                if (newY <= landingY)
                {
                    pos.y = landingY;
                    transform.position = pos;
                    phase = MotionPhase.Resting;
                    phaseTime = 0f;
                    remaining = 0f;
                }
                else
                {
                    pos.y = newY;
                    transform.position = pos;
                    return;
                }
            }

            if (phase == MotionPhase.Throwing)
            {
                float step = Mathf.Min(remaining, Mathf.Max(0f, throwDuration - phaseTime));
                phaseTime += step;
                float t = phaseTime;
                float x = throwOrigin.x + horizontalSpeed * t;
                float y = throwOrigin.y + upwardSpeed * t - 0.5f * gravity * t * t;
                if (phaseTime >= throwDuration)
                {
                    y = throwOrigin.y - landingDrop;
                    transform.position = new Vector3(x, y, throwOrigin.z);
                    phase = MotionPhase.Resting;
                    phaseTime = 0f;
                    remaining -= step;
                }
                else
                {
                    transform.position = new Vector3(x, y, throwOrigin.z);
                    return;
                }
            }

            if (phase == MotionPhase.Resting)
            {
                float wait = groundHold - phaseTime;
                if (remaining < wait)
                {
                    phaseTime += remaining;
                    return;
                }
                remaining -= Mathf.Max(0f, wait);
                phase = MotionPhase.Collecting;
                phaseTime = 0f;
            }

            if (phase == MotionPhase.Collecting && remaining > 0f)
            {
                if (board.inGameUI == null ||
                    !board.inGameUI.TryGetSunTarget(sceneCamera, transform.position.z, out Vector3 targetPos))
                {
                    Die();
                    return;
                }

                Vector3 currentPos = transform.position;
                float moveLerp = 1f - Mathf.Exp(-collectRate * remaining);
                Vector3 nextPos = Vector3.Lerp(currentPos, targetPos, moveLerp);
                transform.position = nextPos;

                float scaleDecay = Mathf.Exp(-shrinkRate * remaining);
                Vector3 scale = transform.localScale * scaleDecay;
                transform.localScale = scale;

                if ((targetPos - nextPos).sqrMagnitude < 0.04f || scale.x < 0.15f)
                    Collect();
            }
        }

        internal override void ResetForPool()
        {
            base.ResetForPool();
            value = 0;
            phase = MotionPhase.Dropping;
            phaseTime = 0f;
            sceneCamera = null;
        }
    }
}
