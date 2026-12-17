using System;

namespace Game.Gameplay
{
    public static class BulkScaleTolerance
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Overlap, Reweigh }

        // Closed mass intervals. A single shared endpoint is a valid overlap.
        public static (Outcome Status, long? MinKg, long? MaxKg, long? GapKg) Compare(
            CargoFit.Feature? declared, int firstNetKg, int firstErrorKg,
            int secondNetKg, int secondErrorKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null, null);
            if (fit != CargoFit.Verdict.Compatible)
                return (Outcome.Unknown, null, null, null);

            if (firstNetKg < 0 || firstErrorKg < 0 || secondNetKg < 0 || secondErrorKg < 0)
                return (Outcome.InvalidInput, null, null, null);

            long lower = Math.Max(0L, Math.Max((long)firstNetKg - firstErrorKg,
                                               (long)secondNetKg - secondErrorKg));
            long upper = Math.Min((long)firstNetKg + firstErrorKg,
                                  (long)secondNetKg + secondErrorKg);
            if (lower > upper)
                return (Outcome.Reweigh, null, null, lower - upper);

            return (Outcome.Overlap, lower, upper, null);
        }
    }
}
