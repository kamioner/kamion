using System;

namespace Game.Gameplay
{
    public static class BulkBucketPlan
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoOption, Available }

        /// <summary>
        /// Inclusive range of positive bucket counts for whole kilograms.
        /// Both counts are zero unless the outcome is Available.
        /// </summary>
        public static (Outcome Status, long MinBuckets, long MaxBuckets) Calculate(
            CargoFit.Feature? declared, long bucketKg, long minKg, long maxKg, long freeKg)
        {
            switch (CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status)
            {
                case CargoFit.Verdict.Compatible:
                    break;
                case CargoFit.Verdict.Incompatible:
                    return (Outcome.Incompatible, 0, 0);
                default:
                    return (Outcome.Unknown, 0, 0);
            }

            if (bucketKg <= 0 || minKg < 0 || maxKg < minKg || freeKg < 0)
                return (Outcome.InvalidInput, 0, 0);

            // Round up without adding bucketKg - 1 to a potentially maximal mass.
            long first = minKg == 0 ? 1 : 1 + (minKg - 1) / bucketKg;
            long last = Math.Min(maxKg, freeKg) / bucketKg;
            if (first > last)
                return (Outcome.NoOption, 0, 0);

            return (Outcome.Available, first, last);
        }
    }
}
