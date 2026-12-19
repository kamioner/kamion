using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerSeals
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Completed }

        [Flags]
        public enum Reason { None = 0, Missing = 1, Changed = 2, Reused = 4 }

        // One manifest entry and its reading per crate. Only flagged crates are returned.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<(string Id, Reason Reasons)> Checks)
            Inspect(CargoFit.Feature? declared, IReadOnlyList<(string Id, string Expected, string Actual)> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Outcome.Blocked, null);
            if (returns == null) return (fit, Outcome.InvalidData, null);
            if (returns.Count == 0) return (fit, Outcome.Infeasible, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var expected = new HashSet<string>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var reused = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in returns)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || !ids.Add(row.Id) ||
                    string.IsNullOrWhiteSpace(row.Expected) || !expected.Add(row.Expected))
                    return (fit, Outcome.InvalidData, null);

                if (!string.IsNullOrWhiteSpace(row.Actual) && !seen.Add(row.Actual))
                    reused.Add(row.Actual);
            }

            // Resolve reuse after all readings so the first crate is flagged too.
            var checks = new List<(string Id, Reason Reasons)>();
            foreach (var row in returns)
            {
                var reasons = string.IsNullOrWhiteSpace(row.Actual) ? Reason.Missing
                    : row.Actual == row.Expected ? Reason.None : Reason.Changed;
                if (reused.Contains(row.Actual)) reasons |= Reason.Reused;
                if (reasons != Reason.None) checks.Add((row.Id, reasons));
            }
            checks.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (fit, Outcome.Completed, checks.AsReadOnly());
        }
    }
}
