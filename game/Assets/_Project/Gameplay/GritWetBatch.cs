namespace Game.Gameplay
{
    public static class GritWetBatch
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Overflow, Fits, OverCapacity }

        // Both masses are available only for Fits and OverCapacity.
        public static (Outcome Status, long? WetKg, long? ExcessKg) Calculate(
            long requiredDryKg, int moisturePermille, long payloadKg, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);

            const int scale = 1000;
            if (requiredDryKg < 0 || payloadKg < 0 || moisturePermille < 0 || moisturePermille >= scale)
                return (Outcome.InvalidInput, null, null);

            // floor(wet * dryShare / 1000) >= target iff wet >= ceil(target * 1000 / dryShare).
            // Split before scaling so only an unrepresentable result signals overflow.
            int dryShare = scale - moisturePermille;
            long whole = requiredDryKg / dryShare;
            long tail = (requiredDryKg % dryShare * scale + dryShare - 1) / dryShare;
            if (whole > (long.MaxValue - tail) / scale)
                return (Outcome.Overflow, null, null);

            long wetKg = whole * scale + tail;
            if (wetKg > payloadKg)
                return (Outcome.OverCapacity, wetKg, wetKg - payloadKg);
            return (Outcome.Fits, wetKg, 0L);
        }
    }
}
