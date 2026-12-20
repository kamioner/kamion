using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FloorballDockWindow
    {
        public enum Status { CargoRejected, InvalidData, NoWindow, Scheduled }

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
            public readonly string Id, DockId;
            public readonly long Start, End;

            public Reservation(string id, string dockId, long start, long end)
            {
                Id = id;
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

        // Absolute simulation minutes, half-open intervals. Only time inside opening hours counts.
        public static (CargoFit.Verdict Cargo, Status State, Slot? Result) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Dock> docks, IReadOnlyList<Reservation> reservations)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, Status.CargoRejected, null);
            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                docks == null || reservations == null)
                return (cargo, Status.InvalidData, null);

            var calendars = new Dictionary<string, List<Reservation>>(StringComparer.Ordinal);
            foreach (var dock in docks)
            {
                if (!ValidId(dock.Id) || dock.Open < 0 || dock.Close <= dock.Open ||
                    calendars.ContainsKey(dock.Id))
                    return (cargo, Status.InvalidData, null);
                calendars.Add(dock.Id, new List<Reservation>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var booking in reservations)
            {
                if (!ValidId(booking.Id) || !ids.Add(booking.Id) ||
                    booking.Start < 0 || booking.End <= booking.Start ||
                    booking.DockId == null || !calendars.TryGetValue(booking.DockId, out var calendar))
                    return (cargo, Status.InvalidData, null);
                calendar.Add(booking);
            }

            Slot? best = null;
            foreach (var dock in docks)
            {
                var calendar = calendars[dock.Id];
                calendar.Sort((a, b) => a.Start != b.Start
                    ? a.Start.CompareTo(b.Start) : string.CompareOrdinal(a.Id, b.Id));
                long start = Math.Max(arrival, dock.Open);
                foreach (var booking in calendar)
                {
                    // Compare distances before adding duration, even near long.MaxValue.
                    if (booking.Start - start >= duration) break;
                    start = Math.Max(start, booking.End);
                }

                if (dock.Close - start < duration) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                    best = new Slot(dock.Id, start, duration, arrival);
            }

            return (cargo, best.HasValue ? Status.Scheduled : Status.NoWindow, best);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
