using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialCrew
    {
        public readonly struct Window
        {
            public readonly long Start, End;

            public Window(long start, long end)
            {
                Start = start;
                End = end;
            }
        }

        public readonly struct Person
        {
            public readonly string Id;
            public readonly IReadOnlyList<Window> Shifts;

            public Person(string id, IReadOnlyList<Window> shifts)
            {
                Id = id;
                Shifts = shifts;
            }
        }

        public enum Outcome { InvalidData, Unavailable, Scheduled }

        // Slot covers exactly the protocol in continuous simulation minutes [Start, End).
        public static (CargoFit.Verdict Fit, Outcome? Status, Window? Slot) Find(
            CargoFit.Feature? declared, Person driver, Person clockmaker, Person host, long minutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var person in new[] { driver, clockmaker, host })
            {
                if (string.IsNullOrWhiteSpace(person.Id) || !ids.Add(person.Id) || person.Shifts == null)
                    return (fit, Outcome.InvalidData, null);
                foreach (var shift in person.Shifts)
                    if (shift.Start < 0 || shift.End <= shift.Start)
                        return (fit, Outcome.InvalidData, null);
            }
            if (minutes <= 0)
                return (fit, Outcome.InvalidData, null);

            var a = Merge(driver.Shifts);
            var b = Merge(clockmaker.Shifts);
            var c = Merge(host.Shifts);
            int i = 0, j = 0, k = 0;
            while (i < a.Count && j < b.Count && k < c.Count)
            {
                long start = Math.Max(a[i].Start, Math.Max(b[j].Start, c[k].Start));
                long end = Math.Min(a[i].End, Math.Min(b[j].End, c[k].End));
                if (end - start >= minutes)
                    return (fit, Outcome.Scheduled, new Window(start, checked(start + minutes)));

                // All shifts ending at this boundary are exhausted, including ties.
                if (a[i].End == end) i++;
                if (b[j].End == end) j++;
                if (c[k].End == end) k++;
            }
            return (fit, Outcome.Unavailable, null);
        }

        static List<Window> Merge(IReadOnlyList<Window> shifts)
        {
            var sorted = new List<Window>(shifts);
            sorted.Sort((x, y) => x.Start.CompareTo(y.Start));
            var merged = new List<Window>();
            foreach (var shift in sorted)
            {
                int last = merged.Count - 1;
                if (last < 0 || merged[last].End < shift.Start)
                    merged.Add(shift);
                else if (merged[last].End < shift.End)
                    merged[last] = new Window(merged[last].Start, shift.End);
            }
            return merged;
        }
    }
}
