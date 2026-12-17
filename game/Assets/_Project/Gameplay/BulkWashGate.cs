using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkWashGate
    {
        public enum Result { Unknown, Incompatible, InvalidInput, MissingRule, NotRequired, Required, Washed }

        public readonly struct Rule
        {
            public readonly string From;
            public readonly string To;
            public readonly bool RequiresWash;

            public Rule(string from, string to, bool requiresWash)
            {
                From = from;
                To = to;
                RequiresWash = requiresWash;
            }
        }

        // Times are simulation seconds. An empty history means no recorded wash.
        public static Result Check(CargoFit.Feature? declared, string previous, string next,
            long lastUnload, long inspection, IReadOnlyList<long> washes, IReadOnlyList<Rule> rules)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return Result.Incompatible;
            if (fit.Status != CargoFit.Verdict.Compatible) return Result.Unknown;

            if (string.IsNullOrWhiteSpace(previous) || string.IsNullOrWhiteSpace(next) ||
                lastUnload < 0 || inspection < lastUnload || washes == null || rules == null)
                return Result.InvalidInput;

            bool washed = false;
            for (int i = 0; i < washes.Count; i++)
            {
                long time = washes[i];
                if (time < 0) return Result.InvalidInput;
                if (time > lastUnload && time < inspection) washed = true;
            }

            var ids = StringComparer.Ordinal;
            var pairs = new HashSet<(string, string)>(); // Default string equality is ordinal.
            bool? required = null;
            for (int i = 0; i < rules.Count; i++)
            {
                Rule rule = rules[i];
                if (string.IsNullOrWhiteSpace(rule.From) || string.IsNullOrWhiteSpace(rule.To) ||
                    !pairs.Add((rule.From, rule.To)))
                    return Result.InvalidInput;

                if (ids.Equals(previous, rule.From) && ids.Equals(next, rule.To))
                    required = rule.RequiresWash;
            }

            if (!required.HasValue) return Result.MissingRule;
            if (!required.Value) return Result.NotRequired;
            return washed ? Result.Washed : Result.Required;
        }
    }
}
