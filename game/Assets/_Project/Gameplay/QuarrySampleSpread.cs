using System;

namespace Game.Gameplay
{
    public static class QuarrySampleSpread
    {
        public enum Decision { NotEvaluated, InvalidInput, RepeatSampling, Accepted, AboveContractLimit }

        // Measurements are absent when the cargo check or input validation stops evaluation.
        public static (CargoFit.Verdict Fit, Decision Outcome, int? SpreadPermille, decimal? MedianPermille)
            Evaluate(CargoFit.Feature? declared, int[] samplesPermille,
                int maxSpreadPermille, int contractMaxPermille)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Decision.NotEvaluated, null, null);

            if (samplesPermille == null || samplesPermille.Length < 3 ||
                !IsPermille(maxSpreadPermille) || !IsPermille(contractMaxPermille))
                return (fit, Decision.InvalidInput, null, null);

            foreach (int sample in samplesPermille)
                if (!IsPermille(sample))
                    return (fit, Decision.InvalidInput, null, null);

            var sorted = (int[])samplesPermille.Clone();
            Array.Sort(sorted);
            int last = sorted.Length - 1;
            int spread = sorted[last] - sorted[0];
            // Both indices coincide for odd counts. Each term is bounded by 1000.
            decimal median = (sorted[last / 2] + sorted[sorted.Length / 2]) / 2m;

            if (spread > maxSpreadPermille)
                return (fit, Decision.RepeatSampling, spread, median);

            var outcome = median <= contractMaxPermille ? Decision.Accepted : Decision.AboveContractLimit;
            return (fit, outcome, spread, median);
        }

        private static bool IsPermille(int value) => value >= 0 && value <= 1000;
    }
}
