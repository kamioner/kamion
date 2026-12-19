using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VolleyballNightLedger
    {
        private const int MinutesPerDay = 24 * 60;

        public readonly struct Trip
        {
            public readonly string Id, HallId;
            public readonly long? PaidMinute; // null for an unpaid trip
            public readonly long RevenueGr, CostGr;

            public Trip(string id, string hallId, long? paidMinute, long revenueGr, long costGr)
            {
                Id = id;
                HallId = hallId;
                PaidMinute = paidMinute;
                RevenueGr = revenueGr;
                CostGr = costGr;
            }
        }

        public readonly struct Row
        {
            public readonly long Day, RevenueGr, CostGr;
            public readonly string HallId;
            public readonly int Count;
            public long BalanceGr => RevenueGr - CostGr;

            internal Row(long day, Trip trip, Row previous)
            {
                Day = day;
                HallId = trip.HallId;
                Count = checked(previous.Count + 1);
                RevenueGr = checked(previous.RevenueGr + trip.RevenueGr);
                CostGr = checked(previous.CostGr + trip.CostGr);
            }
        }

        // Day zero covers [0, 1440). Only paid groups produce rows.
        // Invalid scenarios throw ArgumentException, unrepresentable totals throw OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Row> Rows) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<string> hallIds, IReadOnlyList<Trip> trips)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (hallIds == null) throw new ArgumentNullException(nameof(hallIds));
            if (trips == null) throw new ArgumentNullException(nameof(trips));

            var halls = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in hallIds)
                if (string.IsNullOrWhiteSpace(id) || !halls.Add(id))
                    throw new ArgumentException("Missing or duplicate hall ID.", nameof(hallIds));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<(long, string), Row>();
            foreach (Trip trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id))
                    throw new ArgumentException("Missing or duplicate trip ID.", nameof(trips));
                if (!halls.Contains(trip.HallId))
                    throw new ArgumentException("Unknown hall.", nameof(trips));
                if (trip.PaidMinute < 0 || trip.RevenueGr < 0 || trip.CostGr < 0)
                    throw new ArgumentOutOfRangeException(nameof(trips));
                if (!trip.PaidMinute.HasValue) continue;

                long day = trip.PaidMinute.Value / MinutesPerDay;
                var key = (day, trip.HallId);
                groups.TryGetValue(key, out Row previous);
                groups[key] = new Row(day, trip, previous);
            }

            var rows = new List<Row>(groups.Values);
            rows.Sort((a, b) => a.Day != b.Day
                ? a.Day.CompareTo(b.Day)
                : string.CompareOrdinal(a.HallId, b.HallId));
            return (fit.Status, rows.AsReadOnly());
        }
    }
}
