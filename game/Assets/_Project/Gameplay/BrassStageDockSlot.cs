using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassStageDockSlot
    {
        public enum Status { CargoRejected, InvalidInput, NoSlot, Found }

        public readonly struct Dock
        {
            public readonly string Id;
            public readonly long Open, Close;
            public readonly IReadOnlyList<(long Start, long End)> Reservations;

            public Dock(string id, long open, long close, params (long Start, long End)[] reservations)
            {
                Id = id;
                Open = open;
                Close = close;
                Reservations = reservations;
            }
        }

        public readonly struct Slot
        {
            public readonly string DockId;
            public readonly long Start, End, WaitMinutes;

            internal Slot(string id, long start, long end, long wait)
            {
                DockId = id;
                Start = start;
                End = end;
                WaitMinutes = wait;
            }
        }

        // Continuous simulation minutes. Each dock owns its bookings, including
        // any portions outside its opening window, which do not block service.
        public static (CargoFit.Verdict Fit, Status State, Slot? Selection) Find(
            CargoFit.Feature? declared, long arrival, long duration, IReadOnlyList<Dock> docks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoRejected, null);
            if (arrival < 0 || duration <= 0 || arrival > long.MaxValue - duration || docks == null)
                return (fit, Status.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Slot? best = null;
            foreach (var dock in docks)
            {
                if (string.IsNullOrWhiteSpace(dock.Id) || !ids.Add(dock.Id) ||
                    dock.Open < 0 || dock.Close <= dock.Open || dock.Reservations == null)
                    return (fit, Status.InvalidInput, null);

                var busy = new List<(long Start, long End)>(dock.Reservations);
                foreach (var interval in busy)
                    if (interval.Start < 0 || interval.End <= interval.Start)
                        return (fit, Status.InvalidInput, null);

                busy.Sort((a, b) => a.Start.CompareTo(b.Start));
                long start = Math.Max(arrival, dock.Open);
                foreach (var interval in busy)
                {
                    if (interval.End <= start) continue;
                    if (interval.Start - start >= duration) break;
                    start = interval.End;
                }

                // Check remaining space before adding duration, even near Int64.MaxValue.
                if (dock.Close - start < duration) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                    best = new Slot(dock.Id, start, start + duration, start - arrival);
            }
            return (fit, best.HasValue ? Status.Found : Status.NoSlot, best);
        }
    }
}
