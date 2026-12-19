using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveDockSlot
    {
        public enum Outcome { InvalidData, NoSlot, Found }

        // Absolute simulation minutes, [Start, End). No daily wrap.
        public readonly struct Window
        {
            public readonly long Start, End;

            public Window(long start, long end)
            {
                Start = start;
                End = end;
            }
        }

        public sealed class Dock
        {
            public readonly string Id;
            public readonly IReadOnlyList<Window> Hours, Reservations, Breaks;

            public Dock(string id, IReadOnlyList<Window> hours,
                IReadOnlyList<Window> reservations, IReadOnlyList<Window> breaks)
            {
                Id = id;
                Hours = hours;
                Reservations = reservations;
                Breaks = breaks;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, string DockId, Window? Slot)
            Find(CargoFit.Feature? declared, long arrival, long duration, IReadOnlyList<Dock> docks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null, null);

            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival || docks == null)
                return (fit, Outcome.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            Window? best = null;
            foreach (var dock in docks)
            {
                if (dock == null || string.IsNullOrWhiteSpace(dock.Id) ||
                    dock.Id != dock.Id.Trim() || !ids.Add(dock.Id) ||
                    !Valid(dock.Hours) || !Valid(dock.Reservations) || !Valid(dock.Breaks))
                    return (fit, Outcome.InvalidData, null, null);

                var start = Earliest(dock, arrival, duration);
                if (!start.HasValue) continue;
                if (!best.HasValue || start.Value < best.Value.Start ||
                    (start.Value == best.Value.Start && string.CompareOrdinal(dock.Id, bestId) < 0))
                {
                    bestId = dock.Id;
                    best = new Window(start.Value, checked(start.Value + duration));
                }
            }

            return (fit, best.HasValue ? Outcome.Found : Outcome.NoSlot, bestId, best);
        }

        static bool Valid(IReadOnlyList<Window> windows)
        {
            if (windows == null) return false;
            foreach (var window in windows)
                if (window.Start < 0 || window.End <= window.Start) return false;
            return true;
        }

        static long? Earliest(Dock dock, long arrival, long duration)
        {
            var hours = new List<Window>(dock.Hours);
            var blocks = new List<Window>(dock.Reservations);
            blocks.AddRange(dock.Breaks);
            hours.Sort((a, b) => a.Start.CompareTo(b.Start));
            blocks.Sort((a, b) => a.Start.CompareTo(b.Start));

            int block = 0;
            for (int i = 0; i < hours.Count; i++)
            {
                long start = Math.Max(arrival, hours[i].Start);
                long end = hours[i].End;
                while (i + 1 < hours.Count && hours[i + 1].Start <= end)
                    end = Math.Max(end, hours[++i].End);

                // Keep a block spanning closing time for the next shift.
                while (block < blocks.Count && blocks[block].Start < end)
                {
                    var busy = blocks[block];
                    if (busy.Start - start >= duration) return start;
                    start = Math.Max(start, busy.End);
                    if (busy.End > end) break;
                    block++;
                }
                if (end - start >= duration) return start;
            }
            return null;
        }
    }
}
