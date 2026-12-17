using System;

namespace Game.Gameplay
{
    public static class GrainBlend
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // Zero kg is feasible when the base alone meets both limits.
        public static (Outcome Status, int AddedKg) MaxAddition(
            CargoFit.Feature? declared, int baseKg, int baseBps, int stockKg,
            int additionBps, int limitBps, int capacityKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, 0);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Unknown, 0);

            if (baseKg <= 0 || stockKg < 0 || capacityKg < 0 ||
                baseBps < 0 || additionBps <= baseBps || additionBps > 10000 ||
                limitBps < 0 || limitBps > 10000)
                return (Outcome.InvalidInput, 0);

            if (baseKg > capacityKg || baseBps > limitBps)
                return (Outcome.NoSolution, 0);

            int available = Math.Min(stockKg, capacityKg - baseKg);
            if (additionBps <= limitBps)
                return (Outcome.Success, available);

            // x * (additionBps - limitBps) <= baseKg * (limitBps - baseBps).
            // Widen before multiplication. Only the final kg bound is floored.
            long margin = checked((long)baseKg * (limitBps - baseBps));
            long moistureBound = margin / (additionBps - limitBps);
            return (Outcome.Success, checked((int)Math.Min(available, moistureBound)));
        }
    }
}
