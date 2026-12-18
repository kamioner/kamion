using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomDock
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long From, To;

            public Window(string id, long from, long to)
            {
                Id = id;
                From = from;
                To = to;
            }
        }

        public enum Outcome { Blocked, InvalidData, Unavailable, Scheduled }

        // Absolute simulation minutes [From, To). Window IDs are local to each calendar.
        public static (CargoFit.Verdict Fit, Outcome Status, (long Start, long End, long Wait)? Slot)
            Plan(CargoFit.Feature? declared, long arrival, long duration,
                IReadOnlyList<Window> ramp, IReadOnlyList<Window> crew)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                !TryMerge(ramp, out var ramps) || !TryMerge(crew, out var crews))
                return (fit, Outcome.InvalidData, null);

            int i = 0, j = 0;
            while (i < ramps.Count && j < crews.Count)
            {
                var r = ramps[i];
                var c = crews[j];
                long start = Math.Max(arrival, Math.Max(r.From, c.From));
                // Check capacity before addition, even for a late opening near long.MaxValue.
                if (Math.Min(r.To, c.To) - start >= duration)
                    return (fit, Outcome.Scheduled, (start, start + duration, start - arrival));

                if (r.To <= c.To) i++;
                if (c.To <= r.To) j++;
            }
            return (fit, Outcome.Unavailable, null);
        }

        private static bool TryMerge(IReadOnlyList<Window> source, out List<Window> merged)
        {
            merged = new List<Window>();
            if (source == null) return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<Window>(source.Count);
            foreach (var w in source)
            {
                if (string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) || w.From < 0 || w.To <= w.From)
                    return false;
                sorted.Add(w);
            }

            sorted.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From) : string.CompareOrdinal(a.Id, b.Id));
            foreach (var w in sorted)
            {
                int last = merged.Count - 1;
                if (last < 0 || w.From > merged[last].To)
                    merged.Add(w);
                else if (w.To > merged[last].To)
                    merged[last] = new Window(merged[last].Id, merged[last].From, w.To);
            }
            return true;
        }
    }
}
