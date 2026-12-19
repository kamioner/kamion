using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmDeskSlot
    {
        public enum Outcome { InvalidInput, NoSlot, Found }

        // Absolute simulation minutes, [Start, End). IDs are local to each calendar.
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long Start;
            public readonly long End;

            public Window(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, (long Start, long End)? Slot) Find(
            CargoFit.Feature? declared, long arrival, int canisters, long baseMinutes,
            long minutesPerCanister, IReadOnlyList<Window> driver, IReadOnlyList<Window> archivist)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (arrival < 0 || canisters <= 0 || baseMinutes < 0 || minutesPerCanister < 0 ||
                (baseMinutes == 0 && minutesPerCanister == 0) ||
                minutesPerCanister > (long.MaxValue - baseMinutes) / canisters ||
                !TryMerge(driver, out var left) || !TryMerge(archivist, out var right))
                return (fit, Outcome.InvalidInput, null);

            long duration = baseMinutes + minutesPerCanister * canisters;
            int i = 0, j = 0;
            while (i < left.Count && j < right.Count)
            {
                var a = left[i];
                var b = right[j];
                long start = Math.Max(arrival, Math.Max(a.Start, b.Start));
                long closing = Math.Min(a.End, b.End);
                // Only add when the end is known to fit in the simulation timeline.
                if (closing - start >= duration)
                    return (fit, Outcome.Found, (start, start + duration));

                if (a.End <= b.End) i++;
                if (b.End <= a.End) j++;
            }
            return (fit, Outcome.NoSlot, null);
        }

        private static bool TryMerge(IReadOnlyList<Window> source, out List<Window> merged)
        {
            merged = new List<Window>();
            if (source == null) return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<Window>(source);
            foreach (var w in sorted)
                if (string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) || w.Start < 0 || w.End <= w.Start)
                    return false;

            sorted.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start) : string.CompareOrdinal(a.Id, b.Id));
            foreach (var w in sorted)
            {
                int last = merged.Count - 1;
                if (last < 0 || w.Start > merged[last].End)
                    merged.Add(w);
                else if (w.End > merged[last].End)
                    merged[last] = new Window(merged[last].Id, merged[last].Start, w.End);
            }
            return true;
        }
    }
}
