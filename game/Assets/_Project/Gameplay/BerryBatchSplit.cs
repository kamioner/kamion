using System;

namespace Game.Gameplay
{
    public static class BerryBatchSplit
    {
        public enum Outcome { Success, InvalidData, Infeasible }

        public readonly struct Plan
        {
            public readonly long FullPallets;
            public readonly long RemainingCrates;
            public readonly long TotalGrossGrams;

            internal Plan(long full, long remaining, long gross)
            {
                FullPallets = full;
                RemainingCrates = remaining;
                TotalGrossGrams = gross;
            }
        }

        // Remaining crates travel on one additional pallet, including its tare.
        public static (CargoFit.Verdict Fit, Outcome? Status, Plan? Result) Split(
            CargoFit.Feature? declared, string batchId, long crateCount, long crateGrossGrams,
            long palletSlots, long palletGrossLimitGrams, long palletTareGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);

            if (string.IsNullOrWhiteSpace(batchId) || batchId != batchId.Trim() ||
                crateCount <= 0 || crateGrossGrams <= 0 || palletSlots <= 0 ||
                palletGrossLimitGrams <= 0 || palletTareGrams < 0)
                return (fit.Status, Outcome.InvalidData, null);

            long payload = palletGrossLimitGrams - palletTareGrams;
            if (payload < crateGrossGrams)
                return (fit.Status, Outcome.Infeasible, null);

            long capacity = Math.Min(palletSlots, payload / crateGrossGrams);
            long full = crateCount / capacity;
            long remaining = crateCount % capacity;
            long pallets = full + (remaining == 0 ? 0 : 1);
            try
            {
                long gross = checked(crateCount * crateGrossGrams + pallets * palletTareGrams);
                return (fit.Status, Outcome.Success, new Plan(full, remaining, gross));
            }
            catch (OverflowException)
            {
                return (fit.Status, Outcome.InvalidData, null);
            }
        }
    }
}
