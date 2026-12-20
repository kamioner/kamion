namespace Game.Gameplay
{
    public static class QuarryTrim
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoSolution, Success }

        public readonly struct Result
        {
            public Status Outcome { get; }
            public long PortionsToRemove { get; }
            public long RemainingKg { get; }
            public long ShortfallKg { get; }

            internal Result(Status outcome, long portions = 0, long remaining = 0, long shortfall = 0)
            {
                Outcome = outcome;
                PortionsToRemove = portions;
                RemainingKg = remaining;
                ShortfallKg = shortfall;
            }
        }

        // Quantities are meaningful only on Success. All masses are whole kilograms.
        public static Result Calculate(CargoFit.Feature? declared, long tareKg, long cargoKg,
            long grossLimitKg, long portionKg, long orderedKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (tareKg <= 0 || cargoKg < 0 || grossLimitKg <= 0 || portionKg <= 0 ||
                orderedKg <= 0 || cargoKg > long.MaxValue - tareKg)
                return new Result(Status.InvalidInput);

            if (tareKg > grossLimitKg) return new Result(Status.NoSolution);

            long excess = tareKg + cargoKg - grossLimitKg;
            // Round up without adding portionKg to excess. Bound the product before multiplying.
            long portions = excess > 0 ? 1 + (excess - 1) / portionKg : 0;
            if (portions > cargoKg / portionKg) return new Result(Status.NoSolution);

            long remaining = cargoKg - portions * portionKg;
            return new Result(Status.Success, portions, remaining, System.Math.Max(0L, orderedKg - remaining));
        }
    }
}
