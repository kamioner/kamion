using System;

namespace Game.Gameplay
{
    public static class FlaxOilFill
    {
        public readonly struct Result
        {
            public string BatchId { get; }
            public long Packages { get; }
            public long RemainingMl { get; }
            public bool CanFill => Packages > 0;

            internal Result(string batchId, long packages, long remainingMl)
            {
                BatchId = batchId;
                Packages = packages;
                RemainingMl = remainingMl;
            }
        }

        // One batch and one bottle size. A valid shortage leaves all oil in stock.
        public static (CargoFit.Verdict Verdict, Result? Output) Fill(
            string batchId, long oilMl, long bottleMl, long bottles, long cartons,
            CargoFit.Feature? declared)
        {
            if (string.IsNullOrWhiteSpace(batchId) || batchId != batchId.Trim())
                throw new ArgumentException("Expected a non-empty, trimmed batch ID.", nameof(batchId));
            if (oilMl < 0) throw new ArgumentOutOfRangeException(nameof(oilMl));
            if (bottleMl <= 0) throw new ArgumentOutOfRangeException(nameof(bottleMl));
            if (bottles < 0) throw new ArgumentOutOfRangeException(nameof(bottles));
            if (cartons < 0) throw new ArgumentOutOfRangeException(nameof(cartons));

            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            // Divide first so even the largest stock bounds the product.
            long packages = Math.Min(oilMl / bottleMl, Math.Min(bottles, cartons));
            long remainingMl = checked(oilMl - packages * bottleMl);
            return (verdict, new Result(batchId, packages, remainingMl));
        }
    }
}
