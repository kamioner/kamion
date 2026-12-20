using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishPierDock
    {
        public enum Outcome { CargoBlocked, InvalidData, NoSlot, Assigned }

        // Absolute simulation minutes, half-open intervals. One opening window per pier.
        public static (CargoFit.Verdict Fit, Outcome Status, (string PierId, long Start, long WaitMinutes)? Slot)
            Select(CargoFit.Feature? declared, long arrival, long duration,
                IReadOnlyList<(string Id, long Open, long Close)> piers,
                IReadOnlyList<(string PierId, long From, long To)> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                piers == null || reservations == null)
                return (fit, Outcome.InvalidData, null);

            var schedules = new Dictionary<string, List<(long From, long To)>>(StringComparer.Ordinal);
            foreach (var pier in piers)
            {
                if (string.IsNullOrWhiteSpace(pier.Id) || pier.Open < 0 || pier.Close <= pier.Open ||
                    schedules.ContainsKey(pier.Id))
                    return (fit, Outcome.InvalidData, null);

                schedules.Add(pier.Id, new List<(long, long)>());
            }

            foreach (var booking in reservations)
            {
                if (string.IsNullOrWhiteSpace(booking.PierId) || booking.From < 0 || booking.To <= booking.From ||
                    !schedules.TryGetValue(booking.PierId, out var schedule))
                    return (fit, Outcome.InvalidData, null);

                schedule.Add((booking.From, booking.To));
            }

            (string PierId, long Start, long WaitMinutes)? best = null;
            foreach (var pier in piers)
            {
                long start = Math.Max(arrival, pier.Open);
                var schedule = schedules[pier.Id];
                schedule.Sort((a, b) => a.From.CompareTo(b.From));
                foreach (var booking in schedule)
                {
                    if (booking.From - start >= duration) break;
                    // Overlapping or nested bookings can only advance the candidate.
                    start = Math.Max(start, booking.To);
                }

                if (pier.Close - start < duration) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(pier.Id, best.Value.PierId) < 0))
                    best = (pier.Id, start, start - arrival);
            }

            return (fit, best.HasValue ? Outcome.Assigned : Outcome.NoSlot, best);
        }
    }
}
