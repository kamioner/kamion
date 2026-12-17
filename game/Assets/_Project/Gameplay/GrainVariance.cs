using System;

namespace Game.Gameplay
{
    public static class GrainVariance
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Calculated }

        // Incompatible means no transport solution for the declared equipment.
        public static (Status State, long? DifferenceKg, bool? ExceedsTolerance) Compare(
            long sentKg, long receivedKg, int toleranceBasisPoints, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);

            const int fullScale = 10_000;
            if (sentKg <= 0 || receivedKg < 0 ||
                toleranceBasisPoints < 0 || toleranceBasisPoints > fullScale)
                return (Status.InvalidInput, null, null);

            long difference = checked(receivedKg - sentKg);
            // Both integer products fit exactly in decimal even for long.MaxValue kg.
            bool exceeds = Math.Abs((decimal)difference) * fullScale >
                           (decimal)sentKg * toleranceBasisPoints;
            return (Status.Calculated, difference, exceeds);
        }
    }
}
