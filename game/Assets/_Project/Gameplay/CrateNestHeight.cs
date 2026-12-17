using System;

namespace Game.Gameplay
{
    public static class CrateNestHeight
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoRoomForBase, Fits }

        // Fits includes a bare base. Clearance is defined only for Fits.
        public static (Status State, int Count, int? ClearanceMm) Calculate(
            CargoFit.Feature? declared, int baseMm, int firstMm, int incrementMm,
            int heightLimitMm, int countLimit)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown, 0, null);

            if (baseMm < 0 || firstMm <= 0 || incrementMm <= 0 ||
                heightLimitMm < 0 || countLimit < 0)
                return (Status.InvalidInput, 0, null);
            if (baseMm > heightLimitMm)
                return (Status.NoRoomForBase, 0, null);

            int free = heightLimitMm - baseMm;
            if (countLimit == 0 || free < firstMm)
                return (Status.Fits, 0, free);

            // Bound the product by remaining space before multiplying.
            int remaining = free - firstMm;
            int extra = Math.Min(countLimit - 1, remaining / incrementMm);
            return (Status.Fits, 1 + extra, remaining - extra * incrementMm);
        }
    }
}
