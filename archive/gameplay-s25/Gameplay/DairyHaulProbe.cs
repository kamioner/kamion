using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyHaulProbe
    {
        public enum Outcome { InvalidData, Feasible, Infeasible }

        // One gap between consecutive measurement moments (or a course boundary), [From, Until).
        public readonly struct Gap
        {
            public readonly long From, Until;
            public long Minutes => Until - From;

            internal Gap(long from, long until)
            {
                From = from;
                Until = until;
            }
        }

        public readonly struct Result
        {
            public readonly IReadOnlyList<Gap> ExceededGaps; // gaps longer than MaxGapMinutes, chronological
            public readonly Gap LargestGap;                   // the single largest gap, earliest on tie
            public readonly long MaxGapMinutes;

            internal Result(IReadOnlyList<Gap> exceededGaps, Gap largestGap, long maxGapMinutes)
            {
                ExceededGaps = exceededGaps;
                LargestGap = largestGap;
                MaxGapMinutes = maxGapMinutes;
            }
        }

        // Continuous simulation minutes. Course window is [courseFrom, courseUntil); readings outside
        // it do not split gaps but still take part in the ordering check. A failed equipment check
        // or invalid data leaves both operation fields null.
        public static (CargoFit.Verdict Fit, Outcome? Status, Result? Result) Evaluate(
            CargoFit.Feature? declared, long courseFrom, long courseUntil, long maxGapMinutes,
            IReadOnlyList<long> readings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);

            if (readings == null || courseFrom < 0 || courseUntil <= courseFrom || maxGapMinutes < 0)
                return (fit.Status, Outcome.InvalidData, null);

            long previous = long.MinValue;
            foreach (var minute in readings)
            {
                if (minute < previous)
                    return (fit.Status, Outcome.InvalidData, null); // time went backwards
                previous = minute;
            }

            var all = new List<Gap>();
            long cursor = courseFrom;
            foreach (var minute in readings)
            {
                if (minute < courseFrom || minute >= courseUntil)
                    continue; // outside the half-open course window
                if (minute > cursor)
                    all.Add(new Gap(cursor, minute));
                cursor = minute;
            }
            if (courseUntil > cursor)
                all.Add(new Gap(cursor, courseUntil));

            var exceeded = new List<Gap>();
            var largest = new Gap(courseFrom, courseFrom);
            foreach (var gap in all)
            {
                if (gap.Minutes > maxGapMinutes)
                    exceeded.Add(gap);
                // Strict improvement keeps the earliest gap on tie.
                if (gap.Minutes > largest.Minutes)
                    largest = gap;
            }

            var status = exceeded.Count > 0 ? Outcome.Infeasible : Outcome.Feasible;
            return (fit.Status, status, new Result(exceeded.AsReadOnly(), largest, maxGapMinutes));
        }
    }
}
