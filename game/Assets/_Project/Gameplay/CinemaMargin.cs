using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaMargin
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long FreightGr;

            public Stop(string id, long freightGr)
            {
                Id = id;
                FreightGr = freightGr;
            }
        }

        public readonly struct Result
        {
            public readonly long FreightGr;
            public readonly long FuelGr;
            public readonly long ParkingGr;
            public readonly long NetGr;

            internal Result(long freightGr, long fuelGr, long parkingGr)
            {
                FreightGr = freightGr;
                FuelGr = fuelGr;
                ParkingGr = parkingGr;
                NetGr = checked(freightGr - fuelGr - parkingGr);
            }
        }

        // Parking is the total actually charged, independent of stop confirmations.
        public static (CargoFit.Verdict Status, Result? Margin) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Stop> stops,
            IReadOnlyList<string> confirmedIds, long fuelMl, long priceGrPerLitre, long parkingGr)
        {
            if (stops == null) throw new ArgumentNullException(nameof(stops));
            if (confirmedIds == null) throw new ArgumentNullException(nameof(confirmedIds));
            if (fuelMl < 0) throw new ArgumentOutOfRangeException(nameof(fuelMl));
            if (priceGrPerLitre < 0) throw new ArgumentOutOfRangeException(nameof(priceGrPerLitre));
            if (parkingGr < 0) throw new ArgumentOutOfRangeException(nameof(parkingGr));

            var rates = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || stop.Id.Trim() != stop.Id)
                    throw new ArgumentException("Invalid stop ID.", nameof(stops));
                if (stop.FreightGr < 0) throw new ArgumentOutOfRangeException(nameof(stops));
                if (!rates.TryAdd(stop.Id, stop.FreightGr))
                    throw new ArgumentException("Duplicate stop definition.", nameof(stops));
            }

            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            long freightGr = 0;
            foreach (var id in confirmedIds)
            {
                if (id == null || !rates.TryGetValue(id, out long rate))
                    throw new ArgumentException("Undefined stop ID.", nameof(confirmedIds));
                if (status == CargoFit.Verdict.Compatible && seen.Add(id))
                    freightGr = checked(freightGr + rate);
            }

            if (status != CargoFit.Verdict.Compatible) return (status, null);

            // Decimal keeps the product exact even when it exceeds Int64 before division.
            long fuelGr = checked((long)decimal.Round(
                (decimal)fuelMl * priceGrPerLitre / 1000m, 0, MidpointRounding.AwayFromZero));
            return (status, new Result(freightGr, fuelGr, parkingGr));
        }
    }
}
