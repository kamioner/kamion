using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class JudoHallDock
    {
        public enum Status { CargoRejected, InvalidData, Unavailable, Selected }

        // All intervals are half-open in continuous simulation minutes.
        public static (CargoFit.Verdict Fit, Status State, (string DockId, long Start, long WaitMinutes)? Slot)
            Select(CargoFit.Feature? declared, long arrival, long duration,
                IReadOnlyList<(string Id, long Open, long Close)> docks,
                IReadOnlyList<(string Id, string DockId, long Start, long End)> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoRejected, null);

            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                docks == null || reservations == null)
                return (fit, Status.InvalidData, null);

            var busy = new Dictionary<string, List<(long Start, long End)>>(StringComparer.Ordinal);
            foreach (var dock in docks)
            {
                if (string.IsNullOrWhiteSpace(dock.Id) || busy.ContainsKey(dock.Id) ||
                    dock.Open < 0 || dock.Close <= dock.Open)
                    return (fit, Status.InvalidData, null);
                busy.Add(dock.Id, new List<(long, long)>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in reservations)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) ||
                    r.DockId == null || !busy.TryGetValue(r.DockId, out var intervals) ||
                    r.Start < 0 || r.End <= r.Start)
                    return (fit, Status.InvalidData, null);
                intervals.Add((r.Start, r.End));
            }

            (string DockId, long Start, long WaitMinutes)? best = null;
            foreach (var dock in docks)
            {
                long start = Math.Max(arrival, dock.Open);
                // Stable order for simultaneous bookings. Subtraction avoids end-time overflow.
                foreach (var r in busy[dock.Id].OrderBy(x => x.Start))
                {
                    if (r.Start - start >= duration) break;
                    start = Math.Max(start, r.End);
                }

                if (dock.Close - start < duration) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                    best = (dock.Id, start, start - arrival);
            }

            return (fit, best.HasValue ? Status.Selected : Status.Unavailable, best);
        }
    }
}
