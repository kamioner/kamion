using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillPreloadHold
    {
        public readonly struct Sample
        {
            public readonly long Second;
            public readonly int TenthsC;

            public Sample(long second, int tenthsC)
            {
                Second = second;
                TenthsC = tenthsC;
            }
        }

        // Null durations mean that the equipment check blocked evaluation.
        // Future samples are ignored. Duplicate timestamps are ambiguous.
        public static (CargoFit.Verdict Status, bool CanLoad, long? ContinuousSeconds, long? RemainingSeconds)
            Check(CargoFit.Feature? declared, IReadOnlyList<Sample> samples,
                int minTenthsC, int maxTenthsC, long checkSecond, long validitySeconds, long requiredSeconds)
        {
            var status = CargoFit.Check(CargoFit.Feature.Refrigeration, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, false, null, null);

            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (maxTenthsC < minTenthsC) throw new ArgumentOutOfRangeException(nameof(maxTenthsC));
            if (checkSecond < 0) throw new ArgumentOutOfRangeException(nameof(checkSecond));
            if (validitySeconds <= 0) throw new ArgumentOutOfRangeException(nameof(validitySeconds));
            if (requiredSeconds < 0) throw new ArgumentOutOfRangeException(nameof(requiredSeconds));

            var ordered = new Sample[samples.Count];
            for (int i = 0; i < ordered.Length; i++)
            {
                ordered[i] = samples[i];
                if (ordered[i].Second < 0) throw new ArgumentOutOfRangeException(nameof(samples));
            }
            Array.Sort(ordered, (a, b) => a.Second.CompareTo(b.Second));

            long? start = null;
            long last = 0;
            for (int i = 0; i < ordered.Length; i++)
            {
                Sample sample = ordered[i];
                if (i > 0 && sample.Second == ordered[i - 1].Second)
                    throw new ArgumentException("Duplicate sample time.", nameof(samples));
                if (sample.Second > checkSecond) continue;

                // Ordered nonnegative differences avoid overflow of timestamp + validity.
                if (sample.TenthsC < minTenthsC || sample.TenthsC > maxTenthsC)
                    start = null;
                else if (!start.HasValue || sample.Second - last > validitySeconds)
                    start = sample.Second;
                last = sample.Second;
            }

            // Adjacent intervals touch, but expiry itself requires a fresh reading.
            bool current = start.HasValue && checkSecond - last < validitySeconds;
            long continuous = current ? checkSecond - start.Value : 0;
            long remaining = Math.Max(0L, requiredSeconds - continuous);
            return (status, current && remaining == 0, continuous, remaining);
        }
    }
}
