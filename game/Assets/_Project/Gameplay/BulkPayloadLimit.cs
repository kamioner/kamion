using System;

namespace Game.Gameplay
{
    public static class BulkPayloadLimit
    {
        public enum Constraint { None, Volume, GrossMass, Both, TareOverLimit, InvalidInput }

        // A missing payload means the declaration or numeric input prevents calculation.
        public static (CargoFit.Verdict Fit, int? PayloadKg, Constraint Reason) Calculate(
            CargoFit.Feature? declared, int volumeLiters, int densityGramsPerLiter,
            int grossLimitKg, int tareKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, Constraint.None);

            if (volumeLiters < 0 || densityGramsPerLiter <= 0 || grossLimitKg < 0 || tareKg < 0)
                return (fit, null, Constraint.InvalidInput);
            if (tareKg > grossLimitKg)
                return (fit, 0, Constraint.TareOverLimit);

            // Two nonnegative Int32 factors fit in Int64. Compare only whole kilograms.
            long volumeKg = (long)volumeLiters * densityGramsPerLiter / 1000;
            int remainingKg = grossLimitKg - tareKg;
            var reason = volumeKg == remainingKg ? Constraint.Both
                : volumeKg < remainingKg ? Constraint.Volume : Constraint.GrossMass;
            return (fit, checked((int)Math.Min(volumeKg, remainingKg)), reason);
        }
    }
}
