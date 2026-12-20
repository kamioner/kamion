using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsMidnightLedger
    {
        public readonly struct Trip
        {
            public readonly string Id, HallId;
            public readonly long? PaymentMinute;
            public readonly long RevenueGr, OtherCostGr, FuelLitres;

            public Trip(string id, string hallId, long? paymentMinute, long revenueGr,
                long otherCostGr, long fuelLitres)
            {
                Id = id;
                HallId = hallId;
                PaymentMinute = paymentMinute;
                RevenueGr = revenueGr;
                OtherCostGr = otherCostGr;
                FuelLitres = fuelLitres;
            }
        }

        public readonly struct Row
        {
            public readonly long Day, RevenueGr, CostGr;
            public readonly string HallId;
            public readonly int Count;
            public long BalanceGr => RevenueGr - CostGr;

            internal Row(long day, string hallId, int count, long revenueGr, long costGr)
            {
                Day = day;
                HallId = hallId;
                Count = count;
                RevenueGr = revenueGr;
                CostGr = costGr;
            }
        }

        // Null payment means unpaid. Day zero spans [0, 1440).
        // Invalid input throws ArgumentException, unrepresentable totals throw OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Row> Rows) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<string> hallIds,
            IReadOnlyList<Trip> trips, long fuelPriceGrPerLitre)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (hallIds == null) throw new ArgumentNullException(nameof(hallIds));
            if (trips == null) throw new ArgumentNullException(nameof(trips));
            if (fuelPriceGrPerLitre < 0)
                throw new ArgumentOutOfRangeException(nameof(fuelPriceGrPerLitre));

            var halls = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in hallIds)
                if (string.IsNullOrWhiteSpace(id) || !halls.Add(id))
                    throw new ArgumentException("Missing or duplicate hall ID.", nameof(hallIds));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<(long Day, string HallId), Row>();
            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !seen.Add(trip.Id))
                    throw new ArgumentException("Missing or duplicate trip ID.", nameof(trips));
                if (!halls.Contains(trip.HallId))
                    throw new ArgumentException("Unknown hall for trip " + trip.Id, nameof(trips));
                if (trip.PaymentMinute < 0 || trip.RevenueGr < 0 ||
                    trip.OtherCostGr < 0 || trip.FuelLitres < 0)
                    throw new ArgumentOutOfRangeException(nameof(trips), "Negative value for " + trip.Id);
                if (!trip.PaymentMinute.HasValue) continue;

                long day = trip.PaymentMinute.Value / (24 * 60);
                var key = (day, trip.HallId);
                totals.TryGetValue(key, out var previous);
                checked
                {
                    long cost = trip.OtherCostGr + trip.FuelLitres * fuelPriceGrPerLitre;
                    totals[key] = new Row(day, trip.HallId, previous.Count + 1,
                        previous.RevenueGr + trip.RevenueGr, previous.CostGr + cost);
                }
            }

            var rows = new List<Row>(totals.Values);
            rows.Sort((a, b) => a.Day != b.Day ? a.Day.CompareTo(b.Day)
                : string.CompareOrdinal(a.HallId, b.HallId));
            return (status, rows.AsReadOnly());
        }
    }
}
