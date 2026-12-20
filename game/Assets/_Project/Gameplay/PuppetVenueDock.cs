using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetVenueDock
    {
        public enum Outcome { CargoRejected, InvalidData, NoSlot, Scheduled }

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
            public readonly long From, To;

            public Reservation(string id, string dockId, long from, long to)
            {
                Id = id;
                DockId = dockId;
                From = from;
                To = to;
            }
        }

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

        // Absolute simulation minutes. All intervals are half-open.
        public static (CargoFit.Verdict Verdict, Outcome Status, Slot? Selection) Choose(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Dock> docks, IReadOnlyList<Reservation> reservations)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.CargoRejected, null);

            var invalid = (verdict, Outcome.InvalidData, (Slot?)null);
            if (docks == null || reservations == null || arrival < 0 ||
                duration <= 0 || duration > long.MaxValue - arrival)
                return invalid;

            var calendars = new Dictionary<string, List<Reservation>>(StringComparer.Ordinal);
            foreach (var dock in docks)
            {
                if (string.IsNullOrWhiteSpace(dock.Id) || dock.Open < 0 ||
                    dock.Close <= dock.Open || calendars.ContainsKey(dock.Id))
                    return invalid;
                calendars.Add(dock.Id, new List<Reservation>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var booking in reservations)
            {
                if (string.IsNullOrWhiteSpace(booking.Id) || !ids.Add(booking.Id) ||
                    string.IsNullOrWhiteSpace(booking.DockId) ||
                    !calendars.TryGetValue(booking.DockId, out var calendar) ||
                    booking.From < 0 || booking.To <= booking.From)
                    return invalid;
                calendar.Add(booking);
            }

            Slot? best = null;
            foreach (var dock in docks)
            {
                var calendar = calendars[dock.Id];
                calendar.Sort((x, y) => x.From != y.From
                    ? x.From.CompareTo(y.From) : string.CompareOrdinal(x.Id, y.Id));

                long start = Math.Max(arrival, dock.Open);
                foreach (var booking in calendar)
                {
                    if (booking.To <= start) continue;
                    if (booking.From - start >= duration) break;
                    start = booking.To;
                }

                // Check remaining space before adding duration, even near long.MaxValue.
                if (dock.Close - start < duration) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                    best = new Slot(dock.Id, start, start + duration, start - arrival);
            }

            return (verdict, best.HasValue ? Outcome.Scheduled : Outcome.NoSlot, best);
        }
    }
}
