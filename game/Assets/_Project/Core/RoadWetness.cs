using UnityEngine;

namespace Game.Core
{
    /// <summary>Normalized road wetness published by the current environment for wheel contact queries.</summary>
    public static class RoadWetness
    {
        public static float Value { get; private set; }

        public static void Set(float value) => Value = float.IsNaN(value) ? 0f : Mathf.Clamp01(value);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Value = 0f;
    }
}
