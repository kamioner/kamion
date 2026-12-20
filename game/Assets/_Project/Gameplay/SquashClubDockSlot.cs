using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SquashClubDockSlot
    {
        public enum Outcome { CargoRejected, InvalidData, NoSlot, Found }

        public static (CargoFit.Verdict Verdict, Outcome Status, (string DockId, long WaitMinutes)? Slot)
            Find(CargoFit.Feature? declared, long arrival, long duration,
                IReadOnlyList<(string Id, long Open, long Close)> docks,
                IReadOnlyList<(string DockId, long From, long To)> reservations)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.CargoRejected, null);

            if (arrival < 0 || duration <= 0 || arrival > long.MaxValue - duration ||
                docks == null || reservations == null)
                return (verdict, Outcome.InvalidData, null);

            var occupied = new Dictionary<string, List<(long From, long To)>>(StringComparer.Ordinal);
            foreach (var dock in docks)
            {
                if (string.IsNullOrWhiteSpace(dock.Id) || occupied.ContainsKey(dock.Id) ||
                    dock.Open < 0 || dock.Close <= dock.Open)
                    return (verdict, Outcome.InvalidData, null);

                occupied.Add(dock.Id, new List<(long, long)>());
            }

            foreach (var booking in reservations)
            {
                if (booking.DockId == null || !occupied.TryGetValue(booking.DockId, out var intervals) ||
                    booking.From < 0 || booking.To <= booking.From)
                    return (verdict, Outcome.InvalidData, null);

                intervals.Add((booking.From, booking.To));
            }

            (string DockId, long WaitMinutes)? best = null;
            foreach (var dock in docks)
            {
                var intervals = occupied[dock.Id];
                intervals.Sort((a, b) => a.From.CompareTo(b.From));
                long start = Math.Max(arrival, dock.Open);
                foreach (var interval in intervals)
                {
                    // Comparing the gap avoids overflowing start + duration near long.MaxValue.
                    if (interval.From - start >= duration) break;
                    start = Math.Max(start, interval.To);
                }

                if (dock.Close - start < duration) continue;
                long wait = start - arrival;
                if (!best.HasValue || wait < best.Value.WaitMinutes ||
                    (wait == best.Value.WaitMinutes && string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                    best = (dock.Id, wait);
            }

            return (verdict, best.HasValue ? Outcome.Found : Outcome.NoSlot, best);
        }
    }
}
