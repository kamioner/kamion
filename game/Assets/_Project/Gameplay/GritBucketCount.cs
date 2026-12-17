using System;

namespace Game.Gameplay
{
    public static class GritBucketCount
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // Only Success and NoSolution carry calculated limits.
        public static (Status Outcome, long Count, long UnusedLitres, long UnusedPayloadKg, long RemainingOrderKg)
            Calculate(CargoFit.Feature? declared, string orderId, long freeLitres, long freePayloadKg,
                long remainingOrderKg, long bucketLitres, long bucketKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, 0, 0, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, 0, 0, 0, 0);

            if (string.IsNullOrWhiteSpace(orderId) || freeLitres < 0 || freePayloadKg < 0 ||
                remainingOrderKg < 0 || bucketLitres <= 0 || bucketKg <= 0)
                return (Status.InvalidInput, 0, 0, 0, 0);

            // Divide first so each product is bounded by its original limit.
            long count = Math.Min(freeLitres / bucketLitres, Math.Min(freePayloadKg, remainingOrderKg) / bucketKg);
            checked
            {
                long loadedKg = count * bucketKg;
                return (count == 0 ? Status.NoSolution : Status.Success, count,
                    freeLitres - count * bucketLitres, freePayloadKg - loadedKg, remainingOrderKg - loadedKg);
            }
        }
    }
}
