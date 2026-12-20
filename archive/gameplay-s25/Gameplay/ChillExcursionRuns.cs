using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillExcursionRuns
    {
        public enum Side { Below, Above }

        public readonly struct Run
        {
            public readonly Side Direction;
            public readonly long From;
            public readonly long To;
            public long DurationSeconds => checked(To - From);

            internal Run(Side direction, long from, long to)
            {
                Direction = direction;
                From = from;
                To = to;
            }
        }

        // Simulation seconds [From, To), temperatures in tenths of a degree Celsius.
        // Only compatible declarations require valid measurements.
        public static (CargoFit.Verdict Status, IReadOnlyList<Run> Runs, Run? Longest) Analyze(
            CargoFit.Feature? declared, int minTenths, int maxTenths,
            IReadOnlyList<(long From, long To, int TempTenths)> samples)
        {
            var status = CargoFit.Check(CargoFit.Feature.Refrigeration, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<Run>(), null);

            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (minTenths > maxTenths) throw new ArgumentOutOfRangeException(nameof(minTenths));

            var ordered = new (long From, long To, int TempTenths)[samples.Count];
            for (int i = 0; i < ordered.Length; i++) ordered[i] = samples[i];
            Array.Sort(ordered, (a, b) => a.From.CompareTo(b.From));

            var runs = new List<Run>();
            long previousEnd = 0;
            Run? longest = null;
            foreach (var sample in ordered)
            {
                if (sample.From < previousEnd || sample.To <= sample.From)
                    throw new ArgumentException("Expected nonnegative, nonempty, disjoint intervals.", nameof(samples));
                previousEnd = sample.To;

                if (sample.TempTenths >= minTenths && sample.TempTenths <= maxTenths) continue;
                var side = sample.TempTenths < minTenths ? Side.Below : Side.Above;
                int last = runs.Count - 1;
                var run = new Run(side, sample.From, sample.To);
                if (last >= 0 && runs[last].Direction == side && runs[last].To == sample.From)
                {
                    run = new Run(side, runs[last].From, sample.To);
                    runs[last] = run;
                }
                else
                {
                    runs.Add(run);
                }

                if (!longest.HasValue || run.DurationSeconds > longest.Value.DurationSeconds)
                    longest = run;
            }

            return (status, runs.AsReadOnly(), longest);
        }
    }
}
