using UnityEngine;

namespace GodFruitNinja
{
    public static class FruitNinjaTrajectory
    {
        public static float FallTime(float startY, float verticalSpeed, float landingY, float gravity)
        {
            float g = Mathf.Max(0.01f, -gravity);
            float disc = Mathf.Max(0f, verticalSpeed * verticalSpeed + 2f * g * (startY - landingY));
            float time = (verticalSpeed + Mathf.Sqrt(disc)) / g;
            return Mathf.Max(0.05f, time);
        }

        public static float ConfineHorizontalSpeed(float x, float desiredSpeed, float flightTime, float left, float right, float margin)
        {
            float minX = left + margin;
            float maxX = right - margin;
            if (minX >= maxX) return 0f;
            float t = Mathf.Max(0.05f, flightTime);
            float landingX = Mathf.Clamp(x + desiredSpeed * t, minX, maxX);
            return (landingX - x) / t;
        }
    }
}
