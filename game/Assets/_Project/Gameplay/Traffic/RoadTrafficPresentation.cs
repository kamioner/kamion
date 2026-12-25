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

        public void StepBrake(float acceleration, float speed, float dt)
        {
            // Keep the lamps on at a standstill and across tiny controller corrections.
            if (acceleration < -0.45f || speed < 0.25f) stopHold = 0.18f;
            else stopHold = Math.Max(0f, stopHold - dt);
        }
    }
}
