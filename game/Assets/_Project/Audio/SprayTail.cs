using UnityEngine;

namespace TruckSim.Audio
{
    /// <summary>Per-vehicle spray gain. Road wetness carries the history of rainfall.</summary>
    public sealed class SprayTail
    {
        const float GainPerSecond = 4f; // WORKING_VALUE: full-scale ramp in 0.25 s
        float gain;

        /// <summary>Speed magnitude and road wetness in [0,1]. Returns linear gain in [0,1].</summary>
        public float Advance(float speed01, float wetness01, float deltaSeconds)
        {
            if (!(deltaSeconds > 0f) || float.IsInfinity(deltaSeconds))
                return gain;

            float target = Unit(speed01) * Unit(wetness01);
            gain = Mathf.MoveTowards(gain, target, GainPerSecond * deltaSeconds);
            return gain;
        }

        static float Unit(float value) => float.IsNaN(value) ? 0f : Mathf.Clamp01(value);
    }
}
