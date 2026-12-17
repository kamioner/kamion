namespace Game.Gameplay
{
    public static class GrainDrying
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // Moisture is measured on a wet basis. The target is an upper limit.
        // Only a successful result carries masses.
        public static (Outcome Status, int? FinalKg, int? LossKg) Calculate(
            int massKg, int moistureBps, int targetBps, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);

            const int whole = 10_000;
            if (massKg <= 0 || moistureBps < 0 || moistureBps >= whole ||
                targetBps < 0 || targetBps >= whole)
                return (Outcome.InvalidInput, null, null);

            if (moistureBps <= targetBps)
                return (Outcome.Success, massKg, 0);

            // Preserve dry matter until the single floor division at the end.
            long dryScaled = (long)massKg * (whole - moistureBps);
            int finalKg = checked((int)(dryScaled / (whole - targetBps)));
            if (finalKg == 0) // No positive whole-kilogram delivery remains.
                return (Outcome.NoSolution, null, null);

            return (Outcome.Success, finalKg, massKg - finalKg);
        }
    }
}
