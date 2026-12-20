using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapLedger
    {
        public enum Outcome { Blocked, InvalidData, Overflow, Settled }

        // Trip IDs are global. Null PaidMinute means unpaid.
        public readonly struct Trip
        {
            public readonly string Id, CompanyId, ClientId;
            public readonly bool Successful;
            public readonly long? PaidMinute;
            public readonly long GrossGrosze;

            public Trip(string id, string companyId, string clientId, bool successful,
                long? paidMinute, long grossGrosze)
            {
                Id = id;
                CompanyId = companyId;
                ClientId = clientId;
                Successful = successful;
                PaidMinute = paidMinute;
                GrossGrosze = grossGrosze;
            }
        }

        public sealed class Report
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public long RevenueGrosze { get; }
            public int PaidTrips { get; }
            public IReadOnlyList<(string ClientId, long Minute)> Unlocks { get; }

            internal Report(CargoFit.Verdict fit, Outcome status, long revenue = 0,
                int trips = 0, List<(string, long)> unlocks = null)
            {
                Fit = fit;
                Status = status;
                RevenueGrosze = revenue;
                PaidTrips = trips;
                Unlocks = unlocks == null ? Array.Empty<(string, long)>() :
                    (IReadOnlyList<(string, long)>)unlocks.AsReadOnly();
            }
        }

        // Day zero starts at simulation minute zero. Division avoids overflowing day bounds.
        public static Report Settle(CargoFit.Feature? declared, string companyId, long day,
            IReadOnlyList<Trip> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return new Report(fit, Outcome.Blocked);

            const int minutesPerDay = 24 * 60;
            const int unlockThreshold = 3; // D102
            if (string.IsNullOrWhiteSpace(companyId) || history == null ||
                day < 0 || day > long.MaxValue / minutesPerDay)
                return new Report(fit, Outcome.InvalidData);

            var unique = new Dictionary<string, Trip>(StringComparer.Ordinal);
            var paid = new List<Trip>();
            foreach (var trip in history)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || string.IsNullOrWhiteSpace(trip.CompanyId) ||
                    string.IsNullOrWhiteSpace(trip.ClientId) || trip.PaidMinute < 0 ||
                    trip.GrossGrosze < 0 || (trip.PaidMinute.HasValue && trip.GrossGrosze == 0))
                    return new Report(fit, Outcome.InvalidData);

                if (unique.TryGetValue(trip.Id, out var previous))
                {
                    if (!previous.Equals(trip)) return new Report(fit, Outcome.InvalidData);
                    continue;
                }
                unique.Add(trip.Id, trip);
                if (trip.CompanyId == companyId && trip.Successful && trip.PaidMinute.HasValue &&
                    trip.PaidMinute.Value / minutesPerDay <= day)
                    paid.Add(trip);
            }

            paid.Sort((a, b) =>
            {
                int time = a.PaidMinute.Value.CompareTo(b.PaidMinute.Value);
                if (time != 0) return time;
                int client = string.CompareOrdinal(a.ClientId, b.ClientId);
                return client != 0 ? client : string.CompareOrdinal(a.Id, b.Id);
            });

            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var unlocks = new List<(string, long)>();
            long revenue = 0;
            int trips = 0;
            foreach (var trip in paid)
            {
                counts.TryGetValue(trip.ClientId, out int prior);
                counts[trip.ClientId] = prior + 1;
                long minute = trip.PaidMinute.Value;
                if (minute / minutesPerDay != day) continue;

                if (trip.GrossGrosze > long.MaxValue - revenue)
                    return new Report(fit, Outcome.Overflow);
                revenue += trip.GrossGrosze;
                trips++;
                if (prior + 1 == unlockThreshold) unlocks.Add((trip.ClientId, minute));
            }
            return new Report(fit, Outcome.Settled, revenue, trips, unlocks);
        }
    }
}
