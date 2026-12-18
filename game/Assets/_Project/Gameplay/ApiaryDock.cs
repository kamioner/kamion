using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryDock
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSlot, Found }

        // Half-open interval in simulation minutes from the common origin.
        public readonly struct Reservation
        {
            public readonly string DockId;
            public readonly long Start;
            public readonly long End;

            public Reservation(string dockId, long start, long end)
            {
                DockId = dockId;
                Start = start;
                End = end;
            }
        }

        public static (Status Status, Reservation? Slot) Find(
            CargoFit.Feature? declared, long arrival, long closing, long duration,
            IReadOnlyList<string> docks, IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Unknown, null);

            if (arrival < 0 || closing < arrival || duration <= 0 ||
                docks == null || reservations == null)
                return (Status.InvalidData, null);

            var schedules = new Dictionary<string, List<Reservation>>(StringComparer.Ordinal);
            foreach (string id in docks)
            {
                if (string.IsNullOrWhiteSpace(id) || schedules.ContainsKey(id))
                    return (Status.InvalidData, null);
                schedules.Add(id, new List<Reservation>());
            }

            foreach (var block in reservations)
            {
                if (block.Start < 0 || block.End <= block.Start ||
                    string.IsNullOrWhiteSpace(block.DockId) ||
                    !schedules.TryGetValue(block.DockId, out var schedule))
                    return (Status.InvalidData, null);
                schedule.Add(block);
            }

            Reservation? best = null;
            foreach (var pair in schedules)
            {
                pair.Value.Sort((a, b) => a.Start.CompareTo(b.Start));
                long start = arrival;
                foreach (var block in pair.Value)
                {
                    if (block.Start >= closing || block.Start - start >= duration) break;
                    // Merge overlaps without moving back for nested or past reservations.
                    start = Math.Max(start, block.End);
                }

                // Check remaining time before adding, even at long.MaxValue.
                if (closing - start < duration) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(pair.Key, best.Value.DockId) < 0))
                    best = new Reservation(pair.Key, start, start + duration);
            }
            return (best.HasValue ? Status.Found : Status.NoSlot, best);
        }
    }
}
