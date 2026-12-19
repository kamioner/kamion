using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueCrew
    {
        public readonly struct Window
        {
            public readonly long From, To;
            public Window(long from, long to) => (From, To) = (from, to);
        }

        public readonly struct Installer
        {
            public readonly string Id;
            public readonly IReadOnlyList<Window> Shifts;
            public Installer(string id, IReadOnlyList<Window> shifts) => (Id, Shifts) = (id, shifts);
        }

        public enum Outcome { InvalidData, Unavailable, Found }

        // Continuous simulation minutes, [From, To). Blocked cargo has no operation outcome.
        public static (CargoFit.Verdict Fit, Outcome? Status, Window? Meeting) Find(
            CargoFit.Feature? declared, long arrival, long duration, int required,
            IReadOnlyList<Window> openings, IReadOnlyList<Installer> crew)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                required <= 0 || crew == null || openings == null)
                return (fit, Outcome.InvalidData, null);

            // One union per person, so overlapping shifts contribute at most one vote.
            var changes = new SortedDictionary<long, (long Yard, long People)>();
            if (!AddWindows(openings, true))
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var person in crew)
            {
                if (string.IsNullOrWhiteSpace(person.Id) || person.Id.Trim() != person.Id ||
                    !ids.Add(person.Id) || !AddWindows(person.Shifts, false))
                    return (fit, Outcome.InvalidData, null);
            }

            long yard = 0, people = 0;
            long? start = null;
            foreach (var change in changes)
            {
                long time = change.Key;
                // Check the preceding span before applying all handovers at this minute.
                if (start.HasValue && time - start.Value >= duration)
                    return (fit, Outcome.Found, new Window(start.Value, checked(start.Value + duration)));

                yard += change.Value.Yard;
                people += change.Value.People;
                if (yard == 0 || people < required)
                    start = null;
                else if (!start.HasValue)
                    start = Math.Max(time, arrival);
            }
            return (fit, Outcome.Unavailable, null);

            bool AddWindows(IReadOnlyList<Window> source, bool isYard)
            {
                if (source == null) return false;
                var sorted = new List<Window>(source);
                sorted.Sort((a, b) => a.From.CompareTo(b.From));
                long end = -1;
                foreach (var window in sorted)
                {
                    if (window.From < 0 || window.To <= window.From) return false;
                    if (window.From > end)
                    {
                        if (end >= 0) Change(end, -1);
                        Change(window.From, 1);
                    }
                    end = Math.Max(end, window.To);
                }
                if (end >= 0) Change(end, -1);
                return true;

                void Change(long minute, int delta)
                {
                    changes.TryGetValue(minute, out var current);
                    if (isYard) current.Yard += delta;
                    else current.People += delta;
                    changes[minute] = current;
                }
            }
        }
    }
}
