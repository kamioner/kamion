using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CrateReturnWindow
    {
        public enum Outcome { Unknown, Incompatible, Invalid, Overflow, NoSlot, Scheduled }

        // Absolute simulation seconds, [Start, End).
        public readonly struct Interval
        {
            public readonly long Start, End;
            public Interval(long start, long end) => (Start, End) = (start, end);
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly long? Start, WaitSeconds, End, AmountGrosze;

            internal Result(Outcome status, long? start = null, long? wait = null,
                long? end = null, long? amount = null)
            {
                Status = status;
                Start = start;
                WaitSeconds = wait;
                End = end;
                AmountGrosze = amount;
            }
        }

        // One return. The caller supplies the total amount for display only.
        public static Result Find(CargoFit.Feature? declared, long arrival, int count, int limit,
            long setupSeconds, long secondsPerCrate, long amountGrosze,
            IReadOnlyList<Interval> openings, IReadOnlyList<Interval> breaks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Outcome.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Outcome.Incompatible);

            if (arrival < 0 || count <= 0 || count > limit || setupSeconds < 0 ||
                secondsPerCrate < 0 || (setupSeconds == 0 && secondsPerCrate == 0) ||
                amountGrosze < 0 || !TryMerge(openings, out var hours) ||
                !TryMerge(breaks, out var pauses))
                return new Result(Outcome.Invalid);

            long duration;
            try { duration = checked(setupSeconds + count * secondsPerCrate); }
            catch (OverflowException) { return new Result(Outcome.Overflow); }

            int i = 0;
            foreach (var window in hours)
            {
                long start = Math.Max(arrival, window.Start);
                while (start < window.End)
                {
                    // Keep a pause spanning multiple openings until its end is passed.
                    while (i < pauses.Count && pauses[i].End <= start) i++;
                    long stop = i == pauses.Count ? window.End : Math.Min(window.End, pauses[i].Start);
                    if (stop - start >= duration)
                        return new Result(Outcome.Scheduled, start, start - arrival,
                            start + duration, amountGrosze);
                    if (stop == window.End) break;
                    start = pauses[i].End;
                }
            }
            return new Result(Outcome.NoSlot);
        }

        private static bool TryMerge(IReadOnlyList<Interval> source, out List<Interval> merged)
        {
            merged = new List<Interval>();
            if (source == null) return false;
            var sorted = new List<Interval>(source);
            sorted.Sort((a, b) => a.Start.CompareTo(b.Start));
            foreach (var item in sorted)
            {
                if (item.Start < 0 || item.End <= item.Start) return false;
                int last = merged.Count - 1;
                if (last < 0 || merged[last].End < item.Start)
                    merged.Add(item);
                else if (item.End > merged[last].End)
                    merged[last] = new Interval(merged[last].Start, item.End);
            }
            return true;
        }
    }
}
