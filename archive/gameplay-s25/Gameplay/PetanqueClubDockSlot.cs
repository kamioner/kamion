using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueClubDockSlot
    {
        public enum Outcome { CargoRejected, InvalidData, NoSlot, Assigned }

        public readonly struct Dock
        {
            public readonly string Id;
            public readonly long Opens, Closes;

            public Dock(string id, long opens, long closes)
            {
                Id = id;
                Opens = opens;
                Closes = closes;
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

        public static (CargoFit.Verdict Fit, Outcome Status, Slot? Selection) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Dock> docks, IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoRejected, null);

            if (docks == null || reservations == null || arrival < 0 ||
                duration <= 0 || duration > long.MaxValue - arrival)
                return (fit, Outcome.InvalidData, null);

            var schedules = new Dictionary<string, List<Reservation>>(StringComparer.Ordinal);
            foreach (var dock in docks)
            {
                if (string.IsNullOrWhiteSpace(dock.Id) || schedules.ContainsKey(dock.Id) ||
                    dock.Opens < 0 || dock.Closes <= dock.Opens)
                    return (fit, Outcome.InvalidData, null);
                schedules.Add(dock.Id, new List<Reservation>());
            }

            foreach (var booking in reservations)
            {
                if (booking.DockId == null || !schedules.TryGetValue(booking.DockId, out var busy) ||
                    booking.Start < 0 || booking.End <= booking.Start)
                    return (fit, Outcome.InvalidData, null);
                busy.Add(booking);
            }

            Slot? best = null;
            foreach (var dock in docks)
            {
                var busy = schedules[dock.Id];
                busy.Sort((a, b) => a.Start.CompareTo(b.Start));
                long start = Math.Max(arrival, dock.Opens);
                foreach (var booking in busy)
                {
                    // Only the intersection with working hours blocks service.
                    if (booking.Start >= dock.Closes || booking.Start - start >= duration)
                        break;
                    start = Math.Max(start, booking.End);
                }

                if (dock.Closes - start < duration)
                    continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                    best = new Slot(dock.Id, start, duration, arrival);
            }

            return (fit, best.HasValue ? Outcome.Assigned : Outcome.NoSlot, best);
        }
    }
}
