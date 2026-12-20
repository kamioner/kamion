using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryResidue
    {
        public enum Bed { Clean, Residue }
        public enum Decision { NoDecision, InvalidInput, Unknown, Incompatible, Ready, CleaningRequired }

        public readonly struct Rule
        {
            public readonly string Previous;
            public readonly string Next;
            public readonly bool Allowed;

            public Rule(string previous, string next, bool allowed)
            {
                Previous = previous;
                Next = next;
                Allowed = allowed;
            }
        }

        // A clean bed has no previous fraction ID. Each ordered pair must be unique.
        // Missing rules give no decision, even for equal fractions.
        public static Decision Check(CargoFit.Feature? declared, Bed bed, string previous,
            string next, IReadOnlyList<Rule> rules)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return Decision.Incompatible;
            if (fit.Status != CargoFit.Verdict.Compatible) return Decision.Unknown;

            if (rules == null || string.IsNullOrWhiteSpace(next) ||
                (bed != Bed.Clean && bed != Bed.Residue) ||
                (bed == Bed.Clean ? previous != null : string.IsNullOrWhiteSpace(previous)))
                return Decision.InvalidInput;

            // ValueTuple uses ordinal string equality for both IDs.
            var table = new Dictionary<(string, string), bool>();
            foreach (var rule in rules)
            {
                if (string.IsNullOrWhiteSpace(rule.Previous) || string.IsNullOrWhiteSpace(rule.Next) ||
                    !table.TryAdd((rule.Previous, rule.Next), rule.Allowed))
                    return Decision.InvalidInput;
            }

            if (bed == Bed.Clean) return Decision.Ready;
            if (!table.TryGetValue((previous, next), out bool allowed)) return Decision.NoDecision;
            return allowed ? Decision.Ready : Decision.CleaningRequired;
        }
    }
}
