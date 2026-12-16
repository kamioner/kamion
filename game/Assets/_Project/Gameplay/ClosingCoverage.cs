using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClosingCoverage
    {
        /// <summary>
        /// Inclusive ranges for one company's completed days in strictly increasing order.
        /// Additional observations are keyed by simulation day. Zero PLN counts as observed.
        /// </summary>
        public static IReadOnlyList<(int FirstDay, int LastDay)> MissingRanges(
            IEnumerable<CompanyDaySeries.Day> days,
            IReadOnlyDictionary<int, decimal> observedClosingPln = null)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));

            var ranges = new List<(int FirstDay, int LastDay)>();
            int? first = null;
            int previous = -1;
            foreach (var day in days)
            {
                if (day == null || day.SimulationDay <= previous)
                    throw new ArgumentException("Expected days in strictly increasing order.", nameof(days));

                int current = day.SimulationDay;
                bool observed = day.ObservedClosingPln.HasValue ||
                    observedClosingPln?.ContainsKey(current) == true;
                if (first.HasValue && (observed || current != previous + 1))
                {
                    ranges.Add((first.Value, previous));
                    first = null;
                }
                if (!observed) first ??= current;
                previous = current;
            }

            if (first.HasValue) ranges.Add((first.Value, previous));
            return ranges.AsReadOnly();
        }
    }
}
