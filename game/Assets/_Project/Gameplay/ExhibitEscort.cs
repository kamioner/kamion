using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitEscort
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoWindow, Found }

        // Half-open interval in simulation minutes from the common epoch.
        public readonly struct Window
        {
            public readonly long Start;
            public readonly long End;

            public Window(long start, long end)
            {
                Start = start;
                End = end;
            }
        }

        public static (Status Outcome, Window? Unloading) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Window> courier, IReadOnlyList<Window> caretaker)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (arrival < 0 || duration <= 0 || arrival > long.MaxValue - duration ||
                !TryMerge(courier, out var left) || !TryMerge(caretaker, out var right))
                return (Status.InvalidInput, null);

            int i = 0, j = 0;
            while (i < left.Count && j < right.Count)
            {
                Window a = left[i], b = right[j];
                long start = Math.Max(arrival, Math.Max(a.Start, b.Start));
                long end = Math.Min(a.End, b.End);
                // Compare before adding, even for shifts near long.MaxValue.
                if (end - start >= duration)
                    return (Status.Found, new Window(start, checked(start + duration)));

                if (a.End <= b.End) i++;
                if (b.End <= a.End) j++;
            }
            return (Status.NoWindow, null);
        }

        private static bool TryMerge(IReadOnlyList<Window> shifts, out List<Window> merged)
        {
            merged = new List<Window>();
            if (shifts == null) return false;

            var sorted = new List<Window>(shifts);
            foreach (var shift in sorted)
                if (shift.Start < 0 || shift.End <= shift.Start) return false;

            sorted.Sort((a, b) => a.Start.CompareTo(b.Start));
            foreach (var shift in sorted)
            {
                int last = merged.Count - 1;
                if (last < 0 || shift.Start > merged[last].End)
                    merged.Add(shift);
                else if (shift.End > merged[last].End)
                    merged[last] = new Window(merged[last].Start, shift.End);
            }
            return true;
        }
    }
}
