using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillDoorBudget
    {
        public readonly struct Budget
        {
            public readonly long OpenSeconds;
            public readonly long RemainingSeconds;
            public readonly long ExcessSeconds;

            internal Budget(long open, long limit)
            {
                OpenSeconds = open;
                RemainingSeconds = Math.Max(0, limit - open);
                ExcessSeconds = Math.Max(0, open - limit);
            }
        }

        // All doors share one limit. Intervals use simulation seconds [from, to).
        public static (CargoFit.Verdict Status, Budget? Time) Calculate(
            CargoFit.Feature? declared, long stopFrom, long stopTo, long limitSeconds,
            IReadOnlyList<(long From, long To)> openings)
        {
            var status = CargoFit.Check(CargoFit.Feature.Refrigeration, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (stopFrom < 0) throw new ArgumentOutOfRangeException(nameof(stopFrom));
            if (stopTo < stopFrom) throw new ArgumentOutOfRangeException(nameof(stopTo));
            if (limitSeconds < 0) throw new ArgumentOutOfRangeException(nameof(limitSeconds));
            if (openings == null) throw new ArgumentNullException(nameof(openings));

            var clipped = new List<(long From, long To)>();
            foreach (var period in openings)
            {
                if (period.From < 0 || period.To < period.From)
                    throw new ArgumentOutOfRangeException(nameof(openings));

                long from = Math.Max(stopFrom, period.From);
                long to = Math.Min(stopTo, period.To);
                if (from < to) clipped.Add((from, to));
            }

            // Tuple order is by start, then end. Only count the uncovered tail.
            clipped.Sort();
            long coveredUntil = stopFrom;
            long open = 0;
            foreach (var period in clipped)
            {
                if (period.To <= coveredUntil) continue;
                open = checked(open + (period.To - Math.Max(period.From, coveredUntil)));
                coveredUntil = period.To;
            }
            return (status, new Budget(open, limitSeconds));
        }
    }
}
