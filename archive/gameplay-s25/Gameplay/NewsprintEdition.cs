using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintEdition
    {
        public enum Decision { Unknown, Incompatible, InvalidData, Held, Assigned }

        public readonly struct Rule
        {
            public readonly string Prefix;
            public readonly string EditionId;

            public Rule(string prefix, string editionId)
            {
                Prefix = prefix;
                EditionId = editionId;
            }
        }

        // One dispatch event per call. Repeated visits to a point are independent.
        public static (Decision Status, string PointId, string EditionId) Select(
            CargoFit.Feature? declared, string pointId, string zoneCode, IReadOnlyList<Rule> rules)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown)
                return (Decision.Unknown, pointId, null);
            if (fit != CargoFit.Verdict.Compatible)
                return (Decision.Incompatible, pointId, null);

            if (string.IsNullOrWhiteSpace(pointId) || string.IsNullOrWhiteSpace(zoneCode) || rules == null)
                return (Decision.InvalidData, pointId, null);

            var prefixes = new HashSet<string>(StringComparer.Ordinal);
            Rule best = default;
            foreach (var rule in rules)
            {
                // Validate the entire table, including definitions outside this zone.
                if (string.IsNullOrWhiteSpace(rule.Prefix) || string.IsNullOrWhiteSpace(rule.EditionId)
                    || !prefixes.Add(rule.Prefix))
                    return (Decision.InvalidData, pointId, null);

                if ((best.Prefix == null || rule.Prefix.Length > best.Prefix.Length)
                    && zoneCode.StartsWith(rule.Prefix, StringComparison.Ordinal))
                    best = rule;
            }

            return best.Prefix == null
                ? (Decision.Held, pointId, null)
                : (Decision.Assigned, pointId, best.EditionId);
        }
    }
}
