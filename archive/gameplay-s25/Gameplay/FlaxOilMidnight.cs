using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FlaxOilMidnight
    {
        private const int MinutesPerDay = 24 * 60;

        public readonly struct Trip
        {
            public readonly string Id;
            public readonly long? PaidAtMinute; // Null means unpaid.
            public readonly long RevenueGr;
            public readonly long FuelMl;

            public Trip(string id, long? paidAtMinute, long revenueGr, long fuelMl)
            {
                Id = id;
                PaidAtMinute = paidAtMinute;
                RevenueGr = revenueGr;
                FuelMl = fuelMl;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<string> TripIds { get; }
            public long RevenueGr { get; }
            public long FuelMl { get; }
            public long FuelCostGr { get; }
            public long NetGr => RevenueGr - FuelCostGr;

            internal Report(List<string> ids, long revenueGr, long fuelMl, long fuelCostGr)
            {
                TripIds = ids.AsReadOnly();
                RevenueGr = revenueGr;
                FuelMl = fuelMl;
                FuelCostGr = fuelCostGr;
            }
        }

        // One pallet declaration for the supplied trips. Day zero begins at minute zero.
        public static (CargoFit.Verdict Status, Report Result) Calculate(
            long dayIndex, long priceGrPerLitre, IReadOnlyList<Trip> trips, CargoFit.Feature? declared)
        {
            if (dayIndex < 0 || dayIndex > long.MaxValue / MinutesPerDay)
                throw new ArgumentOutOfRangeException(nameof(dayIndex));
            if (priceGrPerLitre <= 0) throw new ArgumentOutOfRangeException(nameof(priceGrPerLitre));
            if (trips == null) throw new ArgumentNullException(nameof(trips));

            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var ids = new List<string>();
            long revenue = 0, fuel = 0;
            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !seen.Add(trip.Id))
                    throw new ArgumentException("Expected unique, nonblank trip IDs.", nameof(trips));
                if (trip.PaidAtMinute < 0 || trip.RevenueGr < 0 || trip.FuelMl < 0)
                    throw new ArgumentOutOfRangeException(nameof(trips));

                // Division avoids overflowing the upper midnight near long.MaxValue.
                if (status != CargoFit.Verdict.Compatible || trip.PaidAtMinute / MinutesPerDay != dayIndex)
                    continue;

                ids.Add(trip.Id);
                revenue = checked(revenue + trip.RevenueGr);
                fuel = checked(fuel + trip.FuelMl);
            }

            if (status != CargoFit.Verdict.Compatible) return (status, null);
            decimal cost = (decimal)fuel * priceGrPerLitre / 1000m;
            long rounded = (long)decimal.Round(cost, 0, MidpointRounding.AwayFromZero);
            return (status, new Report(ids, revenue, fuel, rounded));
        }
    }
}
