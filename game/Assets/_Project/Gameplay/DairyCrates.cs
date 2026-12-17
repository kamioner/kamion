using System;

namespace Game.Gameplay
{
    public static class DairyCrates
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoCapacity, Success }

        // One free position holds one stack. Counts are unavailable until fit and inputs pass.
        public static (Outcome Status, int? Pickup, int? Remaining) Calculate(
            CargoFit.Feature? declared, int available, int freePositions, int perStack,
            int crateGrams, long freePayloadGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);

            if (available < 0 || freePositions < 0 || perStack <= 0 ||
                crateGrams <= 0 || freePayloadGrams < 0)
                return (Outcome.InvalidInput, null, null);

            // Two nonnegative Int32 factors fit in Int64. Stock bounds the final cast.
            long bySpace = (long)freePositions * perStack;
            long byWeight = freePayloadGrams / crateGrams;
            int pickup = checked((int)Math.Min(available, Math.Min(bySpace, byWeight)));
            var status = pickup == 0 && available > 0 ? Outcome.NoCapacity : Outcome.Success;
            return (status, pickup, available - pickup);
        }
    }
}
