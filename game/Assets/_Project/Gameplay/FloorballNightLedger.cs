using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FloorballNightLedger
    {
        public readonly struct Trip
        {
            public readonly string Id, HallId;
            public readonly long? PaidMinute; // null means unpaid.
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
            public readonly long Day;
            public readonly string HallId;
            public readonly int Count;
            public readonly long RevenueGr, CostGr;
            public long BalanceGr => RevenueGr - CostGr;

            internal Row(long day, Trip trip, Row previous)
            {
                Day = day;
                HallId = trip.HallId;
                checked
                {
                    Count = previous.Count + 1;
                    RevenueGr = previous.RevenueGr + trip.RevenueGr;
                    CostGr = previous.CostGr + trip.CostGr;
                }
            }
        }

        // Day zero starts at minute zero. Invalid manifests throw ArgumentException,
        // unrepresentable totals throw OverflowException. Only cargo refusal yields null rows.
        public static (CargoFit.Verdict Status, IReadOnlyList<Row> Rows) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<string> hallIds, IReadOnlyList<Trip> trips)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (hallIds == null) throw new ArgumentNullException(nameof(hallIds));
            if (trips == null) throw new ArgumentNullException(nameof(trips));
            var halls = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in hallIds)
                if (string.IsNullOrWhiteSpace(id) || !halls.Add(id))
                    throw new ArgumentException("Expected unique nonblank hall IDs.", nameof(hallIds));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<(long, string), Row>();
            foreach (Trip trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id) || !halls.Contains(trip.HallId))
                    throw new ArgumentException("Invalid trip ID or hall reference.", nameof(trips));
                if (trip.PaidMinute < 0 || trip.RevenueGr < 0 || trip.CostGr < 0)
                    throw new ArgumentOutOfRangeException(nameof(trips));
                if (!trip.PaidMinute.HasValue) continue;

                long day = trip.PaidMinute.Value / (24 * 60);
                var key = (day, trip.HallId);
                totals.TryGetValue(key, out Row previous);
                totals[key] = new Row(day, trip, previous);
            }

            var rows = new List<Row>(totals.Values);
            rows.Sort((a, b) => a.Day != b.Day
                ? a.Day.CompareTo(b.Day)
                : string.CompareOrdinal(a.HallId, b.HallId));
            return (fit.Status, rows.AsReadOnly());
        }
    }
}
