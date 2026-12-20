using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingPierDock
    {
        public enum Outcome { CargoBlocked, InvalidData, Unavailable, Selected }

        // Absolute simulation minutes. Each pier has one opening interval [Open, Close).
        public static (CargoFit.Verdict Fit, Outcome Status, (string PierId, long WaitMinutes)? Choice)
            Select(CargoFit.Feature? declared, long arrival, long duration,
                IReadOnlyList<(string Id, long Open, long Close)> piers,
                IReadOnlyList<(string PierId, long Start, long End)> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (arrival < 0 || duration <= 0 || piers == null || reservations == null)
                return (fit, Outcome.InvalidData, null);

            var byPier = new Dictionary<string, List<(long Start, long End)>>(StringComparer.Ordinal);
            foreach (var pier in piers)
            {
                if (string.IsNullOrWhiteSpace(pier.Id) || pier.Open < 0 || pier.Close <= pier.Open ||
                    byPier.ContainsKey(pier.Id))
                    return (fit, Outcome.InvalidData, null);
                byPier.Add(pier.Id, new List<(long, long)>());
            }

            foreach (var booking in reservations)
            {
                if (string.IsNullOrWhiteSpace(booking.PierId) || booking.Start < 0 ||
                    booking.End <= booking.Start || !byPier.TryGetValue(booking.PierId, out var busy))
                    return (fit, Outcome.InvalidData, null);
                busy.Add((booking.Start, booking.End));
            }

            (string PierId, long WaitMinutes)? best = null;
            foreach (var pier in piers)
            {
                long start = Math.Max(arrival, pier.Open);
                if (duration > pier.Close - start) continue;

                var busy = byPier[pier.Id];
                busy.Sort((a, b) => a.Start.CompareTo(b.Start));
                foreach (var interval in busy)
                {
                    if (interval.End <= start) continue;
                    // Subtraction permits exact contact and avoids overflowing start + duration.
                    if (duration <= interval.Start - start) break;
                    start = interval.End;
                }

                if (duration > pier.Close - start) continue;
                long wait = start - arrival;
                if (!best.HasValue || wait < best.Value.WaitMinutes ||
                    (wait == best.Value.WaitMinutes && string.CompareOrdinal(pier.Id, best.Value.PierId) < 0))
                    best = (pier.Id, wait);
            }

            return (fit, best.HasValue ? Outcome.Selected : Outcome.Unavailable, best);
        }
    }
}
