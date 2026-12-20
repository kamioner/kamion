using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class BrassMidnightLedger
    {
        public readonly struct Trip
        {
            public readonly string Id, CultureCentreId;
            public readonly long? PaymentMinute;
            public readonly long RevenueGrosz, CostGrosz;

            public Trip(string id, string centreId, long? paymentMinute, long revenueGrosz, long costGrosz)
            {
                Id = id;
                CultureCentreId = centreId;
                PaymentMinute = paymentMinute;
                RevenueGrosz = revenueGrosz;
                CostGrosz = costGrosz;
            }
        }

        public readonly struct Row
        {
            public readonly long Day;
            public readonly string CultureCentreId;
            public readonly int Count;
            public readonly long RevenueGrosz, CostGrosz;
            public long BalanceGrosz => RevenueGrosz - CostGrosz;

            internal Row(long day, string centreId, int count, long revenue, long cost)
            {
                Day = day;
                CultureCentreId = centreId;
                Count = count;
                RevenueGrosz = revenue;
                CostGrosz = cost;
            }
        }

        // Null payment means unpaid. Day zero starts at simulation minute zero.
        // Invalid data throws ArgumentException, unrepresentable totals throw OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Row> Rows) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<string> centreIds, IReadOnlyList<Trip> trips)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (centreIds == null) throw new ArgumentNullException(nameof(centreIds));
            if (trips == null) throw new ArgumentNullException(nameof(trips));

            var centres = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in centreIds)
                if (string.IsNullOrWhiteSpace(id) || !centres.Add(id))
                    throw new ArgumentException("Invalid or duplicate culture centre ID.", nameof(centreIds));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<(long Day, string CultureCentre), Row>();
            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !seen.Add(trip.Id) || !centres.Contains(trip.CultureCentreId))
                    throw new ArgumentException("Invalid trip ID or culture centre reference.", nameof(trips));
                if (trip.PaymentMinute < 0 || trip.RevenueGrosz < 0 || trip.CostGrosz < 0)
                    throw new ArgumentOutOfRangeException(nameof(trips));
                if (!trip.PaymentMinute.HasValue) continue;

                long day = trip.PaymentMinute.Value / (24 * 60);
                var key = (day, trip.CultureCentreId);
                totals.TryGetValue(key, out var previous);
                checked
                {
                    totals[key] = new Row(day, trip.CultureCentreId, previous.Count + 1,
                        previous.RevenueGrosz + trip.RevenueGrosz, previous.CostGrosz + trip.CostGrosz);
                }
            }

            return (fit.Status, totals.Values.OrderBy(row => row.Day)
                .ThenBy(row => row.CultureCentreId, StringComparer.Ordinal).ToArray());
        }
    }
}
