using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10209. Continuous simulation minutes, half-open intervals.
    public static class ArcheryRangeDock
    {
        public enum Outcome { CargoRejected, InvalidData, Infeasible, Assigned }

        public readonly struct Dock
        {
            public readonly string Id;
            public readonly long Open, Close;

            public Dock(string id, long open, long close)
            {
                Id = id;
                Open = open;
                Close = close;
            }
        }

        public readonly struct Reservation
        {
            public readonly string DockId;
            public readonly long Start, End;

            public Reservation(string dockId, long start, long end)
            {
                DockId = dockId;
                Start = start;
                End = end;
            }
        }

        public readonly struct Slot
        {
            public readonly string DockId;
            public readonly long Start, End, WaitMinutes;

            internal Slot(string dockId, long start, long duration, long arrival)
            {
                DockId = dockId;
                Start = start;
                End = checked(start + duration);
                WaitMinutes = start - arrival;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Slot? Choice) Choose(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Dock> docks, IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoRejected, null);

            if (arrival < 0 || duration <= 0 || arrival > long.MaxValue - duration ||
                docks == null || reservations == null)
                return (fit, Outcome.InvalidData, null);

            var busy = new Dictionary<string, List<Reservation>>(StringComparer.Ordinal);
            foreach (var dock in docks)
            {
                if (string.IsNullOrWhiteSpace(dock.Id) || dock.Id != dock.Id.Trim() ||
                    dock.Open < 0 || dock.Close <= dock.Open || busy.ContainsKey(dock.Id))
                    return (fit, Outcome.InvalidData, null);
                busy.Add(dock.Id, new List<Reservation>());
            }

            foreach (var r in reservations)
            {
                if (r.DockId == null || !busy.TryGetValue(r.DockId, out var schedule) ||
                    r.Start < 0 || r.End <= r.Start)
                    return (fit, Outcome.InvalidData, null);
                schedule.Add(r);
            }

            Slot? best = null;
            foreach (var dock in docks)
            {
                var schedule = busy[dock.Id];
                schedule.Sort((a, b) => a.Start.CompareTo(b.Start));
                long start = Math.Max(arrival, dock.Open);
                foreach (var r in schedule)
                {
                    if (r.End <= start) continue;
                    // Compare the gap before adding duration, even near long.MaxValue.
                    if (r.Start - start >= duration) break;
                    start = r.End;
                }

                if (dock.Close - start < duration) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                    best = new Slot(dock.Id, start, duration, arrival);
            }

            return (fit, best.HasValue ? Outcome.Assigned : Outcome.Infeasible, best);
        }
    }
}
