using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingMidnightLedger
    {
        public enum Status { InvalidData, CargoBlocked, Overflow, Success }

        public readonly struct Trip
        {
            public readonly string Id, PointId;
            public readonly long? PaidMinute; // null oznacza brak płatności
            public readonly long RevenueGr, CostGr;

            public Trip(string id, string pointId, long? paidMinute, long revenueGr, long costGr)
            {
                Id = id;
                PointId = pointId;
                PaidMinute = paidMinute;
                RevenueGr = revenueGr;
                CostGr = costGr;
            }
        }

        public readonly struct Row
        {
            public readonly long Day;
            public readonly string PointId;
            public readonly int Count;
            public readonly long RevenueGr, CostGr;
            public long BalanceGr => RevenueGr - CostGr;

            internal Row(long day, string pointId, int count, long revenueGr, long costGr)
            {
                Day = day;
                PointId = pointId;
                Count = count;
                RevenueGr = revenueGr;
                CostGr = costGr;
            }
        }

        // Doba 0 obejmuje [0, 1440). Wiersze rosnąco po dobie i ID punktu.
        public static (Status State, CargoFit.Verdict Verdict, IReadOnlyList<Row> Rows) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<string> pointIds, IReadOnlyList<Trip> trips)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (Status.CargoBlocked, verdict, null);
            if (pointIds == null || trips == null)
                return (Status.InvalidData, verdict, null);

            var points = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in pointIds)
                if (string.IsNullOrWhiteSpace(id) || !points.Add(id))
                    return (Status.InvalidData, verdict, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<(long Day, string Point), Row>();
            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id) ||
                    !points.Contains(trip.PointId) || trip.PaidMinute < 0 ||
                    trip.RevenueGr < 0 || trip.CostGr < 0)
                    return (Status.InvalidData, verdict, null);
                if (!trip.PaidMinute.HasValue) continue;

                long day = trip.PaidMinute.Value / (24 * 60);
                var key = (day, trip.PointId);
                groups.TryGetValue(key, out var previous);
                if (trip.RevenueGr > long.MaxValue - previous.RevenueGr ||
                    trip.CostGr > long.MaxValue - previous.CostGr)
                    return (Status.Overflow, verdict, null);

                // Licznik ogranicza trips.Count, a różnica dwóch nieujemnych long mieści się w long.
                groups[key] = new Row(day, trip.PointId, previous.Count + 1,
                    previous.RevenueGr + trip.RevenueGr, previous.CostGr + trip.CostGr);
            }

            var rows = new List<Row>(groups.Values);
            rows.Sort((a, b) => a.Day != b.Day
                ? a.Day.CompareTo(b.Day)
                : string.CompareOrdinal(a.PointId, b.PointId));
            return (Status.Success, verdict, rows.AsReadOnly());
        }
    }
}
