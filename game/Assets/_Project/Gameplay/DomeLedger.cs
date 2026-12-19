using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeLedger
    {
        public readonly struct Trip
        {
            public readonly string Id;
            public readonly string CompanyId;
            public readonly long? PaidMinute;
            public readonly long RevenueGr;
            public readonly long FuelMl;

            public Trip(string id, string companyId, long? paidMinute, long revenueGr, long fuelMl)
            {
                Id = id;
                CompanyId = companyId;
                PaidMinute = paidMinute;
                RevenueGr = revenueGr;
                FuelMl = fuelMl;
            }
        }

        public readonly struct Day
        {
            public readonly long Index;
            public readonly long RevenueGr;
            public readonly long FuelGr;
            public long BalanceGr => RevenueGr - FuelGr;

            internal Day(long index, long revenueGr, long fuelGr)
            {
                Index = index;
                RevenueGr = revenueGr;
                FuelGr = fuelGr;
            }
        }

        // One company's pallet trips. Null payment excludes both revenue and fuel.
        // Invalid input throws. A failed fit returns no report, even for an empty batch.
        public static (CargoFit.Verdict Status, IReadOnlyList<Day> Days) Calculate(
            string companyId, int priceGrPerLitre, CargoFit.Feature? declared, IReadOnlyList<Trip> trips)
        {
            if (string.IsNullOrWhiteSpace(companyId)) throw new ArgumentException(nameof(companyId));
            if (priceGrPerLitre <= 0) throw new ArgumentOutOfRangeException(nameof(priceGrPerLitre));
            if (trips == null) throw new ArgumentNullException(nameof(trips));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id))
                    throw new ArgumentException("Missing or duplicate trip ID.", nameof(trips));
                if (!string.Equals(companyId, trip.CompanyId, StringComparison.Ordinal))
                    throw new ArgumentException("Unexpected company.", nameof(trips));
                if (trip.PaidMinute < 0 || trip.RevenueGr < 0 || trip.FuelMl < 0)
                    throw new ArgumentOutOfRangeException(nameof(trips));
            }

            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            var days = new SortedDictionary<long, Day>();
            foreach (var trip in trips)
            {
                if (!trip.PaidMinute.HasValue) continue;
                long index = trip.PaidMinute.Value / (24 * 60);
                days.TryGetValue(index, out var previous);
                // Decimal holds the exact product of nonnegative Int64 and Int32.
                long fuelGr = (long)decimal.Round(trip.FuelMl * (decimal)priceGrPerLitre / 1000m,
                    0, MidpointRounding.AwayFromZero);
                checked
                {
                    days[index] = new Day(index, previous.RevenueGr + trip.RevenueGr,
                        previous.FuelGr + fuelGr);
                }
            }
            return (status, new List<Day>(days.Values).AsReadOnly());
        }
    }
}
