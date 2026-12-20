using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GrainAuger
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Completed }

        // Times are nonnegative simulation minutes from one epoch. Breaks are [From, To).
        // A partial final minute counts in full. Shortfall is defined only for valid schedules.
        public static (Status Outcome, long? FinishMinute, long? ShortfallKg) Calculate(
            CargoFit.Feature? declared, long targetKg, long kgPerMinute,
            long startMinute, long shiftEndMinute, IReadOnlyList<(long From, long To)> breaks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);

            if (targetKg <= 0 || kgPerMinute <= 0 || startMinute < 0 ||
                shiftEndMinute <= startMinute || breaks == null)
                return (Status.InvalidInput, null, null);

            var stops = new List<(long From, long To)>();
            foreach (var stop in breaks)
            {
                if (stop.From < 0 || stop.To <= stop.From)
                    return (Status.InvalidInput, null, null);
                if (stop.To > startMinute && stop.From < shiftEndMinute)
                    stops.Add((stop.From, Math.Min(stop.To, shiftEndMinute)));
            }
            stops.Sort((a, b) => a.From.CompareTo(b.From));

            long cursor = startMinute;
            long remaining = targetKg;
            long? FeedUntil(long end)
            {
                long available = end - cursor;
                long needed = 1 + (remaining - 1) / kgPerMinute;
                if (needed <= available)
                    return checked(cursor + needed);

                // Only multiply when the product is strictly below remaining.
                remaining = checked(remaining - available * kgPerMinute);
                return null;
            }

            foreach (var stop in stops)
            {
                if (stop.From > cursor && FeedUntil(stop.From) is long finish)
                    return (Status.Completed, finish, 0L);
                // Overlapping stops extend the same pause without rewinding time.
                cursor = Math.Max(cursor, stop.To);
            }

            if (FeedUntil(shiftEndMinute) is long completion)
                return (Status.Completed, completion, 0L);
            return (Status.NoSolution, null, remaining);
        }
    }
}
