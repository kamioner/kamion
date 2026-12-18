using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarrySieveYield
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Insufficient, Covered }

        // Only Covered and Insufficient carry a mass balance. An empty sample means no stock.
        public static (Outcome Status, long AcceptedKg, long BelowKg, long AboveKg, long ShortfallKg)
            Calculate(CargoFit.Feature? declared, decimal lowerMm, decimal upperMm, long targetKg,
                IReadOnlyList<(string Id, decimal DiameterMm, long MassKg)> sample)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, 0, 0, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, 0, 0, 0, 0);

            if (sample == null || lowerMm < 0 || upperMm <= lowerMm || targetKg < 0)
                return (Outcome.InvalidInput, 0, 0, 0, 0);

            long total = 0, accepted = 0, below = 0, above = 0;
            foreach (var grain in sample)
            {
                // Bounding the total also protects each non-negative subtotal.
                if (string.IsNullOrWhiteSpace(grain.Id) || grain.DiameterMm < 0 ||
                    grain.MassKg < 0 || grain.MassKg > long.MaxValue - total)
                    return (Outcome.InvalidInput, 0, 0, 0, 0);

                total += grain.MassKg;
                if (grain.DiameterMm < lowerMm)
                    below += grain.MassKg;
                else if (grain.DiameterMm >= upperMm)
                    above += grain.MassKg;
                else
                    accepted += grain.MassKg;
            }

            return accepted < targetKg
                ? (Outcome.Insufficient, accepted, below, above, targetKg - accepted)
                : (Outcome.Covered, accepted, below, above, 0L);
        }
    }
}
