using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillDailyMinutes
    {
        // Day i covers [midnights[i], midnights[i+1]) in simulation seconds.
        // A missing total distinguishes unavailable reports from zero runtime.
        public static (CargoFit.Verdict Status, IReadOnlyList<long> DailySeconds, long? TotalSeconds) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<long> midnights,
            IReadOnlyList<(long Start, long End)> runs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Array.Empty<long>(), null);

            if (midnights == null) throw new ArgumentNullException(nameof(midnights));
            if (runs == null) throw new ArgumentNullException(nameof(runs));
            if (midnights.Count < 2 || midnights[0] < 0)
                throw new ArgumentException("Expected a nonnegative report window.", nameof(midnights));
            for (int i = 1; i < midnights.Count; i++)
                if (midnights[i] <= midnights[i - 1])
                    throw new ArgumentException("Midnights must increase.", nameof(midnights));

            var sorted = new (long Start, long End)[runs.Count];
            for (int i = 0; i < sorted.Length; i++)
                sorted[i] = runs[i];
            Array.Sort(sorted, (a, b) => a.Start.CompareTo(b.Start));

            var daily = new long[midnights.Count - 1];
            long total = 0;
            long previousEnd = 0;
            int day = 0;
            foreach (var run in sorted)
            {
                if (run.Start < previousEnd || run.End <= run.Start)
                    throw new ArgumentException("Expected nonnegative, nonempty, disjoint runs.", nameof(runs));
                previousEnd = run.End;

                long start = Math.Max(run.Start, midnights[0]);
                long end = Math.Min(run.End, midnights[daily.Length]);
                if (start >= end) continue;

                // Disjoint runs let the day cursor move only forward.
                total = checked(total + (end - start));
                while (start < end)
                {
                    while (midnights[day + 1] <= start) day++;
                    long stop = Math.Min(end, midnights[day + 1]);
                    daily[day] = checked(daily[day] + (stop - start));
                    start = stop;
                }
            }
            return (fit.Status, Array.AsReadOnly(daily), total);
        }
    }
}
