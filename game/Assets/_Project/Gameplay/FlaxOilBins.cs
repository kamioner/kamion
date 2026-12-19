using System;

namespace Game.Gameplay
{
    public static class FlaxOilBins
    {
        public readonly struct Plan
        {
            public long RequiredBins { get; }
            public long MissingBins { get; }
            public long LastBinGrams { get; }

            internal Plan(long required, long available, long lastGrams)
            {
                RequiredBins = required;
                MissingBins = Math.Max(0L, required - available);
                LastBinGrams = lastGrams;
            }
        }

        public static (CargoFit.Verdict Status, Plan? Result) Calculate(
            long harvestGrams, long capacityGrams, long availableBins, CargoFit.Feature? declared)
        {
            if (harvestGrams < 0)
                throw new ArgumentOutOfRangeException(nameof(harvestGrams));
            if (capacityGrams <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacityGrams));
            if (availableBins < 0)
                throw new ArgumentOutOfRangeException(nameof(availableBins));

            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);
            if (harvestGrams == 0)
                return (status, new Plan(0, availableBins, 0));

            // Reserve one gram for the last bin so exact multiples end with a full bin.
            long preceding = Math.DivRem(harvestGrams - 1, capacityGrams, out long remainder);
            return (status, new Plan(preceding + 1, availableBins, remainder + 1));
        }
    }
}
