using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyDoors
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, WithinLimit, Exceeded }

        // Half-open intervals in simulation minutes since the same epoch.
        // Zero budget is exhausted at arrival. Exactly using the budget is allowed.
        public static (Outcome Status, long? OpenMinutes, long? ExhaustedAt) Evaluate(
            CargoFit.Feature? declared, long arrival, long departure, long limitMinutes,
            IReadOnlyList<(long From, long To)> left, IReadOnlyList<(long From, long To)> right)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Outcome.Incompatible, null, null);

            var windows = new List<(long From, long To)>();
            if (arrival < 0 || departure <= arrival || limitMinutes < 0 ||
                !Clip(left) || !Clip(right))
                return (Outcome.InvalidInput, null, null);

            windows.Sort((a, b) => a.From.CompareTo(b.From));
            long coveredUntil = arrival;
            long total = 0;
            long? exhausted = limitMinutes == 0 ? arrival : (long?)null;
            foreach (var window in windows)
            {
                long start = Math.Max(coveredUntil, window.From);
                if (start >= window.To) continue;

                // Only disjoint tails contribute, so total cannot exceed departure - arrival.
                long next = checked(total + (window.To - start));
                if (!exhausted.HasValue && next >= limitMinutes)
                    exhausted = checked(start + (limitMinutes - total));
                total = next;
                coveredUntil = window.To;
            }
            return (total > limitMinutes ? Outcome.Exceeded : Outcome.WithinLimit, total, exhausted);

            bool Clip(IReadOnlyList<(long From, long To)> openings)
            {
                if (openings == null) return false;
                foreach (var opening in openings)
                {
                    if (opening.From < 0 || opening.To <= opening.From) return false;
                    long from = Math.Max(arrival, opening.From);
                    long to = Math.Min(departure, opening.To);
                    if (from < to) windows.Add((from, to));
                }
                return true;
            }
        }
    }
}
