using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryWaterMass
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Fits, Overloaded }

        // Overloaded means no feasible trip at the supplied limit.
        // Margin is positive for spare capacity and negative for excess mass.
        public static (Outcome Status, long? TotalGrams, long? MarginGrams) Check(
            CargoFit.Feature? declared, long weighedGrams, long limitGrams,
            IReadOnlyList<(long AppliedGrams, long DrainedGrams)> pallets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);

            if (weighedGrams < 0 || limitGrams < 0 || pallets == null || pallets.Count == 0)
                return (Outcome.InvalidInput, null, null);

            long total = weighedGrams;
            for (int i = 0; i < pallets.Count; i++)
            {
                var (applied, drained) = pallets[i];
                if (drained < 0 || applied < drained)
                    return (Outcome.InvalidInput, null, null);

                long retained = applied - drained;
                if (retained > long.MaxValue - total)
                    return (Outcome.InvalidInput, null, null);
                total += retained;
            }

            return (total <= limitGrams ? Outcome.Fits : Outcome.Overloaded, total, limitGrams - total);
        }
    }
}
