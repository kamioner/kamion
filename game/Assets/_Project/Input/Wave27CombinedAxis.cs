using System;
using System.Collections.Generic;

namespace Game.Controls
{
    public static class Wave27CombinedAxis
    {
        public enum Result { Inconclusive, Independent, Combined }

        // Three snapshots from one device, keyed by control path. Noise is in raw units.
        // Each pedal must move exactly one axis. Only Combined returns a proposed binding.
        public static Result Detect(IReadOnlyDictionary<string, float> rest,
            IReadOnlyDictionary<string, float> throttle, IReadOnlyDictionary<string, float> brake,
            float noise, out WheelAxisBinding binding)
        {
            binding = null;
            if (rest == null || throttle == null || brake == null || !Finite(noise) || noise < 0 ||
                rest.Count != throttle.Count || rest.Count != brake.Count)
                return Result.Inconclusive;

            string gasId = null, brakeId = null;
            foreach (var sample in rest)
            {
                string id = sample.Key;
                if (string.IsNullOrWhiteSpace(id) || !Finite(sample.Value) ||
                    !throttle.TryGetValue(id, out float gas) || !brake.TryGetValue(id, out float stop))
                    return Result.Inconclusive;

                float dg = gas - sample.Value, db = stop - sample.Value;
                if (!Finite(dg) || !Finite(db)) return Result.Inconclusive;
                if (Math.Abs(dg) > noise)
                {
                    if (gasId != null) return Result.Inconclusive;
                    gasId = id;
                }
                if (Math.Abs(db) > noise)
                {
                    if (brakeId != null) return Result.Inconclusive;
                    brakeId = id;
                }
            }

            if (gasId == null || brakeId == null) return Result.Inconclusive;
            if (gasId != brakeId) return Result.Independent;

            float centre = rest[gasId], g = throttle[gasId], b = brake[gasId];
            if ((g > centre) == (b > centre)) return Result.Inconclusive;

            var calibration = AxisCalibration.Steering(Math.Min(g, b), centre, Math.Max(g, b));
            calibration.invert = g < centre;
            calibration.Sanitize();
            if (!Matches(centre, 0, 0) || !Matches(g, 1, 0) || !Matches(b, 0, 1))
                return Result.Inconclusive;

            binding = new WheelAxisBinding { control = gasId, calibrated = true, calibration = calibration };
            return Result.Combined;

            bool Matches(float raw, float expectedGas, float expectedBrake)
            {
                WheelAxisMath.SplitCombined(raw, calibration, out float gas, out float stop);
                return gas == expectedGas && stop == expectedBrake;
            }
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
