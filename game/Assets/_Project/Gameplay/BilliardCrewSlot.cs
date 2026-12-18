using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardCrewSlot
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

        public enum Outcome { Blocked, InvalidData, NoSlot, Scheduled }

        // Absolute simulation minutes, half-open intervals. IDs are local to each calendar.
        public static (CargoFit.Verdict Fit, Outcome Status, long? Start, long? End) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Window> crew, IReadOnlyList<Window> ramp)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null, null);

            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                !TryMerge(crew, out var people) || !TryMerge(ramp, out var dock))
                return (fit, Outcome.InvalidData, null, null);

            int i = 0, j = 0;
            while (i < people.Count && j < dock.Count)
            {
                var a = people[i];
                var b = dock[j];
                long start = Math.Max(arrival, Math.Max(a.From, b.From));
                // Compare remaining time before adding, even for windows near long.MaxValue.
                if (Math.Min(a.To, b.To) - start >= duration)
                    return (fit, Outcome.Scheduled, start, checked(start + duration));

                if (a.To <= b.To) i++;
                if (b.To <= a.To) j++;
            }
            return (fit, Outcome.NoSlot, null, null);
        }

        private static bool TryMerge(IReadOnlyList<Window> input, out List<Window> merged)
        {
            merged = new List<Window>();
            if (input == null) return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<Window>(input.Count);
            foreach (var w in input)
            {
                if (string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) ||
                    w.From < 0 || w.To <= w.From)
                    return false;
                sorted.Add(w);
            }

            sorted.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From)
                : StringComparer.Ordinal.Compare(a.Id, b.Id));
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
