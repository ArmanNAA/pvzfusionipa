using UnityEngine;

namespace GodFruitNinja
{
    public sealed class FruitSwipeTracker
    {
        public const float IdleBreak = 0.14f;

        private static int serial;
        private float lastMove;
        private Vector2 direction;
        private bool active;

        public int GestureId { get; private set; }

        public int Sample(bool held, Vector2 movement, float time)
        {
            if (!held)
            {
                Suspend();
                return 0;
            }

            if (movement.sqrMagnitude >= 0.0001f)
            {
                Vector2 dir = movement.normalized;
                bool reset = !active
                    || (time - lastMove) > IdleBreak
                    || (direction.sqrMagnitude > 0.0001f && Vector2.Dot(direction, dir) < 0.15f);

                if (reset)
                {
                    serial++;
                    GestureId = serial;
                }

                direction = dir;
                lastMove = time;
                active = true;
                return GestureId;
            }

            if (active && (time - lastMove) > IdleBreak)
            {
                active = false;
                GestureId = 0;
                direction = Vector2.zero;
            }

            return GestureId;
        }

        public void Suspend()
        {
            active = false;
            GestureId = 0;
            direction = Vector2.zero;
        }
    }
}
