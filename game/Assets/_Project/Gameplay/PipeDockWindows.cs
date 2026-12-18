using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeDockWindows
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long From, Until;

            public Window(string id, long from, long until)
            {
                Id = id;
                From = from;
                Until = until;
            }
        }

        // Continuous simulation minutes, [From, Until). A compatible vehicle with
        // null wait has no slot. Invalid schedules throw after the cargo gate.
        public static (CargoFit.Verdict Status, long? WaitMinutes) Find(
            CargoFit.Feature? declared, long arrival, long loadingMinutes,
            IReadOnlyList<Window> crew, IReadOnlyList<Window> vehicle)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (arrival < 0) throw new ArgumentOutOfRangeException(nameof(arrival));
            if (loadingMinutes <= 0 || loadingMinutes > long.MaxValue - arrival)
                throw new ArgumentOutOfRangeException(nameof(loadingMinutes));

            var people = Merge(crew, nameof(crew));
            var truck = Merge(vehicle, nameof(vehicle));
            int i = 0, j = 0;
            while (i < people.Count && j < truck.Count)
            {
                long start = Math.Max(arrival, Math.Max(people[i].From, truck[j].From));
                long end = Math.Min(people[i].Until, truck[j].Until);
                // Subtraction is safe even if a late candidate would overflow on addition.
                if (end - start >= loadingMinutes)
                    return (fit.Status, start - arrival);

                if (people[i].Until == end) i++;
                if (truck[j].Until == end) j++;
            }
            return (fit.Status, null);
        }

        // Window IDs are local to each calendar.
        private static List<Window> Merge(IReadOnlyList<Window> calendar, string parameter)
        {
            if (calendar == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<Window>(calendar.Count);
            foreach (var window in calendar)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || window.Id.Trim() != window.Id ||
                    !ids.Add(window.Id))
                    throw new ArgumentException("Expected a unique, trimmed window ID.", parameter);
                if (window.From < 0 || window.Until <= window.From)
                    throw new ArgumentOutOfRangeException(parameter);
                sorted.Add(window);
            }
            sorted.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From)
                : string.CompareOrdinal(a.Id, b.Id));

            var merged = new List<Window>();
            foreach (var window in sorted)
            {
                int last = merged.Count - 1;
                if (last < 0 || merged[last].Until < window.From)
                    merged.Add(window);
                else if (window.Until > merged[last].Until)
                    merged[last] = new Window(merged[last].Id, merged[last].From, window.Until);
            }
            return merged;
        }
    }
}
