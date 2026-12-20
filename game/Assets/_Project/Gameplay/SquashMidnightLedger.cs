using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SquashMidnightLedger
    {
        // One entry per trip. Null payment time means the trip is still unpaid.
        public readonly struct Trip
        {
            public readonly string Id, ClubId;
            public readonly long? PaidMinute;
            public readonly long RevenueGr, CostGr;

            public Trip(string id, string clubId, long? paidMinute, long revenueGr, long costGr)
            {
                Id = id;
                ClubId = clubId;
                PaidMinute = paidMinute;
                RevenueGr = revenueGr;
                CostGr = costGr;
            }
        }

        public readonly struct Row
        {
            public readonly long Day;
            public readonly string ClubId;
            public readonly int Count;
            public readonly long RevenueGr, CostGr;
            public long BalanceGr => RevenueGr - CostGr;

            internal Row(long day, Trip trip, Row previous)
            {
                Day = day;
                ClubId = trip.ClubId;
                checked
                {
                    Count = previous.Count + 1;
                    RevenueGr = previous.RevenueGr + trip.RevenueGr;
                    CostGr = previous.CostGr + trip.CostGr;
                }
            }
        }

        // Day zero starts at simulation minute zero. Invalid inputs and overflow
        // throw before any rows are published. Only a blocked fit returns null rows.
        public static (CargoFit.Verdict Status, IReadOnlyList<Row> Rows) Build(
            CargoFit.Feature? declared, IReadOnlyList<string> clubIds, IReadOnlyList<Trip> trips)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (clubIds == null) throw new ArgumentNullException(nameof(clubIds));
            if (trips == null) throw new ArgumentNullException(nameof(trips));

            var clubs = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in clubIds)
                if (string.IsNullOrWhiteSpace(id) || !clubs.Add(id))
                    throw new ArgumentException("Missing or duplicate club ID.", nameof(clubIds));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<(long Day, string ClubId), Row>();
            foreach (Trip trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id))
                    throw new ArgumentException("Missing or duplicate trip ID.", nameof(trips));
                if (!clubs.Contains(trip.ClubId))
                    throw new ArgumentException("Unknown club.", nameof(trips));
                if (trip.PaidMinute < 0 || trip.RevenueGr < 0 || trip.CostGr < 0)
                    throw new ArgumentOutOfRangeException(nameof(trips));

                if (!trip.PaidMinute.HasValue) continue;
                long day = trip.PaidMinute.Value / (24 * 60);
                var key = (day, trip.ClubId);
                groups.TryGetValue(key, out Row previous);
                groups[key] = new Row(day, trip, previous);
            }

            var rows = new List<Row>(groups.Values);
            rows.Sort((a, b) => a.Day != b.Day
                ? a.Day.CompareTo(b.Day)
                : string.CompareOrdinal(a.ClubId, b.ClubId));
            return (fit.Status, rows.AsReadOnly());
        }
    }
}
