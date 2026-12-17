using System;

namespace Game.Gameplay
{
    // Quote for a single return of empty crates on pallets. No ledger changes.
    public static class CrateDetourValue
    {
        public readonly struct Result
        {
            public CargoFit.Verdict Status { get; }
            public long? FuelCostGr { get; }
            public long? MinimumRefundGr { get; }
            public long? NetGr { get; }

            internal Result(CargoFit.Verdict status, long? fuel = null,
                long? minimum = null, long? net = null)
            {
                Status = status;
                FuelCostGr = fuel;
                MinimumRefundGr = minimum;
                NetGr = net;
            }
        }

        public static Result Evaluate(CargoFit.Feature? declared, long possibleRefundGr,
            long pointFeeGr, long extraFuelMl, long fuelPriceGrPerLitre)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status);

            if (possibleRefundGr < 0) throw new ArgumentOutOfRangeException(nameof(possibleRefundGr));
            if (pointFeeGr < 0) throw new ArgumentOutOfRangeException(nameof(pointFeeGr));
            if (extraFuelMl < 0) throw new ArgumentOutOfRangeException(nameof(extraFuelMl));
            if (fuelPriceGrPerLitre < 0) throw new ArgumentOutOfRangeException(nameof(fuelPriceGrPerLitre));

            // Keep the product exact even when only the rounded cost fits in Int64.
            decimal costGr = (decimal)extraFuelMl * fuelPriceGrPerLitre / 1000m;
            long fuel = (long)decimal.Round(costGr, 0, MidpointRounding.AwayFromZero);
            long minimum = checked(pointFeeGr + fuel);
            return new Result(status, fuel, minimum, possibleRefundGr - minimum);
        }
    }
}
