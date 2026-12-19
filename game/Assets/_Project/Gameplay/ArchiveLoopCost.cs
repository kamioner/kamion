using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveLoopCost
    {
        public readonly struct Leg
        {
            public readonly string Id;
            public readonly long FuelMl;
            public readonly long ParkingGr;

            public Leg(string id, long fuelMl, long parkingGr)
            {
                Id = id;
                FuelMl = fuelMl;
                ParkingGr = parkingGr;
            }
        }

        public readonly struct Result
        {
            public readonly long FuelMl;
            public readonly long FuelGr;
            public readonly long ParkingGr;
            public readonly long TotalGr;
            public readonly long NetGr;

            internal Result(long fuelMl, long fuelGr, long parkingGr, long paymentGr)
            {
                FuelMl = fuelMl;
                FuelGr = fuelGr;
                ParkingGr = parkingGr;
                TotalGr = checked(fuelGr + parkingGr);
                NetGr = paymentGr - TotalGr;
            }
        }

        // Brak wyniku oznacza odmowę CargoFit. Błędne dane i przepełnienia zgłaszamy wyjątkami.
        public static (CargoFit.Verdict Status, Result? Cost) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Leg> legs, long priceGrPerLitre, long paymentGr)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (legs == null) throw new ArgumentNullException(nameof(legs));
            if (legs.Count == 0) throw new ArgumentException("Brak odcinków.", nameof(legs));
            if (priceGrPerLitre <= 0) throw new ArgumentOutOfRangeException(nameof(priceGrPerLitre));
            if (paymentGr < 0) throw new ArgumentOutOfRangeException(nameof(paymentGr));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long ml = 0, parking = 0;
            foreach (var leg in legs)
            {
                if (string.IsNullOrWhiteSpace(leg.Id) || !ids.Add(leg.Id))
                    throw new ArgumentException("Brak lub duplikat ID odcinka.", nameof(legs));
                if (leg.FuelMl < 0 || leg.ParkingGr < 0)
                    throw new ArgumentOutOfRangeException(nameof(legs));
                ml = checked(ml + leg.FuelMl);
                parking = checked(parking + leg.ParkingGr);
            }

            // Iloczyn może przekroczyć long, choć kwota po przeliczeniu na litry się mieści.
            decimal exactGr = (decimal)ml * priceGrPerLitre / 1000m;
            long fuel = (long)decimal.Round(exactGr, 0, MidpointRounding.AwayFromZero);
            return (fit.Status, new Result(ml, fuel, parking, paymentGr));
        }
    }
}
