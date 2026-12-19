using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourPickup
    {
        public readonly struct Interval
        {
            public readonly string Id;
            public readonly long From, To;

            public Interval(string id, long from, long to)
            {
                Id = id;
                From = from;
                To = to;
            }
        }

        public readonly struct Slot
        {
            public readonly string WindowId;
            public readonly long Start, End, WaitMinutes;

            internal Slot(string windowId, long start, long end, long arrival)
            {
                WindowId = windowId;
                Start = start;
                End = end;
                WaitMinutes = start - arrival;
            }
        }

        // Continuous simulation minutes. A compatible verdict with no slot means
        // no single warehouse window fits. Invalid schedules throw ArgumentException.
        public static (CargoFit.Verdict Verdict, Slot? Loading) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Interval> windows, IReadOnlyList<Interval> forkliftBusy)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (arrival < 0) throw new ArgumentOutOfRangeException(nameof(arrival));
            if (duration <= 0) throw new ArgumentOutOfRangeException(nameof(duration));

            var openings = OrderedCopy(windows, nameof(windows));
            var busy = OrderedCopy(forkliftBusy, nameof(forkliftBusy));
            long start = arrival;
            int index = 0;
            Slot? best = null;
            foreach (var window in openings)
            {
                // Starts only move forward. A gap too short for this load
                // cannot become usable in a later-opening window.
                start = Math.Max(start, window.From);
                if (best.HasValue && start > best.Value.Start) break;
                while (index < busy.Count && busy[index].From - start < duration)
                {
                    start = Math.Max(start, busy[index].To);
                    index++;
                }

                // Check remaining space before adding, even at long.MaxValue.
                if (window.To - start < duration) continue;
                if (!best.HasValue || string.CompareOrdinal(window.Id, best.Value.WindowId) < 0)
                    best = new Slot(window.Id, start, start + duration, arrival);
            }
            return (verdict, best);
        }

        private static List<Interval> OrderedCopy(IReadOnlyList<Interval> source, string parameter)
        {
            if (source == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var copy = new List<Interval>(source.Count);
            foreach (var item in source)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() || !ids.Add(item.Id))
                    throw new ArgumentException("Expected a unique, nonblank, trimmed ID.", parameter);
                if (item.From < 0 || item.To <= item.From)
                    throw new ArgumentException("Expected 0 <= From < To.", parameter);
                copy.Add(item);
            }
            copy.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From)
                : string.CompareOrdinal(a.Id, b.Id));
            return copy;
        }
    }
}
