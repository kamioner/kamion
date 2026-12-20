using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillTraceGaps
    {
        public readonly struct Sample
        {
            public readonly long Second;
            public readonly int TemperatureTenthsC;

            public Sample(long second, int temperatureTenthsC)
            {
                Second = second;
                TemperatureTenthsC = temperatureTenthsC;
            }
        }

        public readonly struct Gap
        {
            public readonly long Start;
            public readonly long End;

            public Gap(long start, long end)
            {
                Start = start;
                End = end;
            }
        }

        // All intervals are [start, end) in simulation seconds. Any recorded
        // temperature counts as coverage, including out-of-band readings.
        public static (CargoFit.Verdict Status, IReadOnlyList<Gap> Gaps) Find(
            CargoFit.Feature? declared, long start, long end, long validitySeconds,
            IReadOnlyList<Sample> samples)
        {
            var status = CargoFit.Check(CargoFit.Feature.Refrigeration, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<Gap>());

            if (start < 0) throw new ArgumentOutOfRangeException(nameof(start));
            if (end <= start) throw new ArgumentOutOfRangeException(nameof(end));
            if (validitySeconds <= 0) throw new ArgumentOutOfRangeException(nameof(validitySeconds));
            if (samples == null) throw new ArgumentNullException(nameof(samples));

            var times = new List<long>();
            foreach (var sample in samples)
            {
                if (sample.Second < 0) throw new ArgumentOutOfRangeException(nameof(samples));
                if (sample.Second < end) times.Add(sample.Second);
            }
            times.Sort();

            var gaps = new List<Gap>();
            long cursor = start;
            foreach (long time in times)
            {
                if (time > cursor) gaps.Add(new Gap(cursor, time));
                // Clip before addition so expiry cannot overflow.
                long expiry = time + Math.Min(validitySeconds, end - time);
                cursor = Math.Max(cursor, expiry);
                if (cursor == end) break;
            }
            if (cursor < end) gaps.Add(new Gap(cursor, end));
            return (status, gaps.AsReadOnly());
        }
    }
}
