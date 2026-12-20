using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GrainSeal
    {
        public enum Outcome { Skipped, InvalidInput, NoSolution, Match }
        public enum Issue { Missing, Foreign, Swapped }

        // A null chamber means the number is absent on that side of the check.
        public readonly struct Difference
        {
            public readonly Issue Kind;
            public readonly string Number;
            public readonly string ExpectedChamber;
            public readonly string ActualChamber;

            internal Difference(Issue kind, string number, string expected, string actual)
            {
                Kind = kind;
                Number = number;
                ExpectedChamber = expected;
                ActualChamber = actual;
            }
        }

        // Omit unsealed chambers from observed. Each misplaced number is reported once.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Difference> Differences) Check(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Chamber, string Number)> waybill,
            IReadOnlyList<(string Chamber, string Number)> observed)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Skipped, Array.Empty<Difference>());

            if (waybill == null || waybill.Count == 0 || !TryIndex(waybill, out var expected)
                || !TryIndex(observed, out var actual))
                return (fit, Outcome.InvalidInput, Array.Empty<Difference>());

            var differences = new List<Difference>();
            foreach (var entry in expected)
            {
                if (!actual.TryGetValue(entry.Key, out var chamber))
                    differences.Add(new Difference(Issue.Missing, entry.Key, entry.Value, null));
                else if (chamber != entry.Value)
                    differences.Add(new Difference(Issue.Swapped, entry.Key, entry.Value, chamber));
            }
            foreach (var entry in actual)
                if (!expected.ContainsKey(entry.Key))
                    differences.Add(new Difference(Issue.Foreign, entry.Key, null, entry.Value));

            differences.Sort((a, b) => string.CompareOrdinal(a.Number, b.Number));
            return (fit, differences.Count == 0 ? Outcome.Match : Outcome.NoSolution,
                differences.AsReadOnly());
        }

        private static bool TryIndex(IReadOnlyList<(string Chamber, string Number)> rows,
            out Dictionary<string, string> byNumber)
        {
            byNumber = new Dictionary<string, string>(StringComparer.Ordinal);
            if (rows == null) return false;

            var chambers = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
                if (string.IsNullOrWhiteSpace(row.Chamber) || string.IsNullOrWhiteSpace(row.Number)
                    || !chambers.Add(row.Chamber) || !byNumber.TryAdd(row.Number, row.Chamber))
                    return false;
            return true;
        }
    }
}
