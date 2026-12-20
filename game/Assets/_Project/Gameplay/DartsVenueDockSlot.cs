using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsVenueDockSlot
    {
        public enum Outcome { CargoRejected, InvalidData, NoSlot, Assigned }

        public readonly struct Slot
        {
            public readonly string DockId;
            public readonly long Start, End, WaitMinutes;

            internal Slot(string dockId, long start, long end, long waitMinutes)
            {
                DockId = dockId;
                Start = start;
                End = end;
                WaitMinutes = waitMinutes;
            }
        }

        // All windows are [start, end) in absolute simulation minutes.
        public static (CargoFit.Verdict Fit, Outcome Status, Slot? Booking) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<(string Id, long Open, long Close)> docks,
            IReadOnlyList<(string DockId, long Start, long End)> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoRejected, null);

            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                docks == null || reservations == null)
                return (fit, Outcome.InvalidData, null);

            var busy = new Dictionary<string, List<(long Start, long End)>>(StringComparer.Ordinal);
            foreach (var dock in docks)
            {
                if (string.IsNullOrWhiteSpace(dock.Id) || dock.Open < 0 ||
                    dock.Close <= dock.Open || busy.ContainsKey(dock.Id))
                    return (fit, Outcome.InvalidData, null);
                busy.Add(dock.Id, new List<(long, long)>());
            }

            foreach (var item in reservations)
            {
                if (item.DockId == null || !busy.TryGetValue(item.DockId, out var schedule) ||
                    item.Start < 0 || item.End <= item.Start)
                    return (fit, Outcome.InvalidData, null);
                schedule.Add((item.Start, item.End));
            }

            Slot? best = null;
            foreach (var dock in docks)
            {
                var schedule = busy[dock.Id];
                schedule.Sort();
                long start = Math.Max(arrival, dock.Open);
                foreach (var interval in schedule)
                {
                    if (interval.Start - start >= duration) break;
                    start = Math.Max(start, interval.End);
                }

                // Check remaining space before adding duration, even near long.MaxValue.
                if (dock.Close - start < duration) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                    best = new Slot(dock.Id, start, start + duration, start - arrival);
            }

            return (fit, best.HasValue ? Outcome.Assigned : Outcome.NoSlot, best);
        }
    }
}
