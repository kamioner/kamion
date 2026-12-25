using System;

namespace Game.Gameplay.Traffic
{
    // One instance per pool slot. All thresholds are WORKING_VALUE.
    internal struct RoadTrafficPresentation
    {
        float stopHold;
        public bool Braking => stopHold > 0f;

        public static bool LightsOn(float sunDegrees, float rain, float wetness) =>
            sunDegrees < 6f || rain > 0f || wetness >= 0.25f;

        // Use relative velocity, not position differences across an origin shift. The sound peaks beside
        // the truck and fades to zero before the source is retired. Positive closing speed raises pitch.
        public static float PassBy(float distance, float carSpeed, float relativeSpeed, float closing,
            float interior, out float pitch)
        {
            pitch = (1.08f + Math.Clamp(carSpeed / 100f, 0f, 0.3f)) * (343f / (343f - Math.Clamp(closing, -65f, 65f)));
            if (distance >= 60f || relativeSpeed <= 2f || carSpeed <= 1f) return 0f;
            float near = Math.Clamp((60f - distance) / 55f, 0f, 1f);
            float motion = Math.Min(1f, (relativeSpeed - 2f) / 28f) * Math.Min(1f, (carSpeed - 1f) / 12f);
            return 0.52f * near * near * near * motion * (1f - 0.55f * interior);
        }

        public void StepBrake(float acceleration, float speed, float dt)
        {
            // Keep the lamps on at a standstill and across tiny controller corrections.
            if (acceleration < -0.45f || speed < 0.25f) stopHold = 0.18f;
            else stopHold = Math.Max(0f, stopHold - dt);
        }
    }
}
