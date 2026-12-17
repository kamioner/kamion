using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GrainGrade
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoMatch, Accepted }

        [Flags]
        public enum Reason
        {
            None = 0,
            ExcessMoisture = 1,
            ExcessImpurities = 2,
            LowProtein = 4
        }

        // All measurements and limits are basis points. List order determines priority.
        public static (Status Outcome, string GradeId, IReadOnlyList<(string Id, Reason Reasons)> Rejected)
            Evaluate(CargoFit.Feature? declared, int moistureBp, int impuritiesBp, int proteinBp,
                IReadOnlyList<(string Id, int MaxMoistureBp, int MaxImpuritiesBp, int MinProteinBp)> rules)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            var empty = Array.Empty<(string, Reason)>();
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown,
                    null, empty);

            if (!Valid(moistureBp) || !Valid(impuritiesBp) || !Valid(proteinBp) || rules == null)
                return (Status.InvalidInput, null, empty);

            // Validate even lower priorities so a match cannot hide a malformed configuration.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rule in rules)
                if (string.IsNullOrWhiteSpace(rule.Id) || !ids.Add(rule.Id) ||
                    !Valid(rule.MaxMoistureBp) || !Valid(rule.MaxImpuritiesBp) || !Valid(rule.MinProteinBp))
                    return (Status.InvalidInput, null, empty);

            var rejected = new List<(string, Reason)>();
            foreach (var rule in rules)
            {
                var reasons = Reason.None;
                if (moistureBp > rule.MaxMoistureBp) reasons |= Reason.ExcessMoisture;
                if (impuritiesBp > rule.MaxImpuritiesBp) reasons |= Reason.ExcessImpurities;
                if (proteinBp < rule.MinProteinBp) reasons |= Reason.LowProtein;
                if (reasons == Reason.None)
                    return (Status.Accepted, rule.Id, rejected);
                rejected.Add((rule.Id, reasons));
            }
            return (Status.NoMatch, null, rejected);
        }

        private static bool Valid(int bp) => bp >= 0 && bp <= 10_000;
    }
}
