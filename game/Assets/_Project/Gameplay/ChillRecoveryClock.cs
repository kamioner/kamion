using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillRecoveryClock
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NotConfirmed, Confirmed }

        public readonly struct Segment
        {
            public readonly long From, To;
            public readonly int TenthsC;

            public Segment(long from, long to, int tenthsC)
            {
                From = from;
                To = to;
                TenthsC = tenthsC;
            }
        }

        // All timestamps are nonnegative simulation seconds. Delay starts at closure.
        public static (Outcome Status, long? DelaySeconds) Evaluate(
            CargoFit.Feature? declared, long closedAt, long reopenedAt,
            int minTenthsC, int maxTenthsC, long stableSeconds, IReadOnlyList<Segment> measurements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Outcome.Unknown, null);

            if (closedAt < 0 || reopenedAt <= closedAt || minTenthsC > maxTenthsC ||
                stableSeconds <= 0 || measurements == null)
                return (Outcome.InvalidInput, null);

            var sorted = new Segment[measurements.Count];
            for (int i = 0; i < sorted.Length; i++) sorted[i] = measurements[i];
            Array.Sort(sorted, (a, b) => a.From.CompareTo(b.From));

            // Validate the entire series, including samples after an early confirmation.
            long previousEnd = 0;
            foreach (var s in sorted)
            {
                if (s.From < previousEnd || s.To <= s.From) return (Outcome.InvalidInput, null);
                previousEnd = s.To;
            }

            long start = closedAt, end = closedAt;
            foreach (var s in sorted)
            {
                if (s.From >= reopenedAt) break;
                if (s.To <= closedAt || s.TenthsC < minTenthsC || s.TenthsC > maxTenthsC)
                    continue;

                // Only touching in-band intervals extend the same run.
                if (s.From > end) start = s.From;
                end = Math.Min(s.To, reopenedAt);
                // Prove the sum fits before adding, even at long.MaxValue.
                if (end - start >= stableSeconds)
                    return (Outcome.Confirmed, checked(start - closedAt + stableSeconds));
            }
            return (Outcome.NotConfirmed, null);
        }
    }
}
