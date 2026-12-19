namespace Game.Gameplay
{
    public static class CulletResidue
    {
        private const int Million = 1_000_000;

        public enum Outcome { FitRejected, InvalidInput, Infeasible, Success }

        public readonly struct Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public long? RemoveGrams { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, long? removeGrams = null)
            {
                Fit = fit;
                Status = status;
                RemoveGrams = removeGrams;
            }
        }

        // A course requires a nonempty new load. Only foreign residue can be removed.
        public static Result Calculate(CargoFit.Feature? declared, long residueGrams,
            long newLoadGrams, int limitPpm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.FitRejected);
            if (residueGrams < 0 || newLoadGrams < 0 || limitPpm < 0 || limitPpm > Million)
                return new Result(fit, Outcome.InvalidInput);
            if (newLoadGrams == 0)
                return new Result(fit, Outcome.Infeasible);

            // Remaining r must satisfy r * (Million - limit) <= newLoad * limit.
            // Both integer products fit exactly in decimal even for long.MaxValue.
            decimal allowed = (decimal)newLoadGrams * limitPpm;
            int factor = Million - limitPpm;
            if ((decimal)residueGrams * factor <= allowed)
                return new Result(fit, Outcome.Success, 0);

            // Here factor > 0 and the integer quotient is smaller than residueGrams.
            long keep = (long)((allowed - allowed % factor) / factor);
            return new Result(fit, Outcome.Success, residueGrams - keep);
        }
    }
}
