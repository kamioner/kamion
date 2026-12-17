using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryHopperFlush
    {
        public enum Outcome { NotEvaluated, InvalidInput, MissingTransition, InsufficientMass, Complete }

        // Portion indices follow feed order. Only evaluated results carry a mass balance.
        public static (CargoFit.Verdict Fit, Outcome Status, long? RemainingKg,
            IReadOnlyList<(long SetAsideKg, long CleanKg)> Portions) Calculate(
            CargoFit.Feature? declared, string previous, string next,
            IReadOnlyList<(string From, string To, long RequiredKg)> transitions,
            IReadOnlyList<long> portionsKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            var empty = Array.Empty<(long, long)>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, null, empty);

            if (string.IsNullOrWhiteSpace(previous) || string.IsNullOrWhiteSpace(next) ||
                transitions == null || portionsKg == null)
                return (fit, Outcome.InvalidInput, null, empty);

            // Tuple string equality is ordinal. A repeated directed edge is ambiguous.
            var seen = new HashSet<(string, string)>();
            long? requiredKg = null;
            foreach (var row in transitions)
            {
                if (string.IsNullOrWhiteSpace(row.From) || string.IsNullOrWhiteSpace(row.To) ||
                    row.RequiredKg < 0 || !seen.Add((row.From, row.To)))
                    return (fit, Outcome.InvalidInput, null, empty);
                if (row.From == previous && row.To == next)
                    requiredKg = row.RequiredKg;
            }

            foreach (long kg in portionsKg)
                if (kg < 0)
                    return (fit, Outcome.InvalidInput, null, empty);

            if (!requiredKg.HasValue)
                return (fit, Outcome.MissingTransition, null, empty);

            long remaining = requiredKg.Value;
            var portions = new (long SetAsideKg, long CleanKg)[portionsKg.Count];
            // Avoid summing the batch. Both differences stay in [0, long.MaxValue].
            for (int i = 0; i < portions.Length; i++)
            {
                long kg = portionsKg[i];
                long held = Math.Min(remaining, kg);
                portions[i] = (held, checked(kg - held));
                remaining = checked(remaining - held);
            }

            return (fit, remaining == 0 ? Outcome.Complete : Outcome.InsufficientMass,
                remaining, portions);
        }
    }
}
