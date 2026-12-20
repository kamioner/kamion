using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryShade
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, WithinLimit, NoSolution }

        // All intervals are half-open, in simulation minutes since the same epoch.
        // NoSolution means the supplied schedule exceeds the limit.
        public static (Outcome Status, long? UncoveredMinutes, long? ExcessMinutes) Evaluate(
            CargoFit.Feature? declared, long start, long end, long limitMinutes,
            IReadOnlyList<(long From, long To)> shade)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);

            if (start < 0 || end <= start || limitMinutes < 0 || shade == null)
                return (Outcome.InvalidInput, null, null);

            var periods = new List<(long From, long To)>();
            foreach (var (from, to) in shade)
            {
                if (from < 0 || to <= from)
                    return (Outcome.InvalidInput, null, null);
                if (from < end && to > start)
                    periods.Add((Math.Max(start, from), Math.Min(end, to)));
            }

            periods.Sort((a, b) => a.From.CompareTo(b.From));
            // Disjoint gaps sum to at most end - start, even with duplicate periods.
            checked
            {
                long cursor = start;
                long uncovered = 0;
                foreach (var (from, to) in periods)
                {
                    if (from > cursor)
                        uncovered += from - cursor;
                    cursor = Math.Max(cursor, to);
                }
                uncovered += end - cursor;
                long excess = Math.Max(0L, uncovered - limitMinutes);
                return (excess == 0 ? Outcome.WithinLimit : Outcome.NoSolution, uncovered, excess);
            }
        }
    }
}
