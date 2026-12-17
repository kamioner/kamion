using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CrateGradeGate
    {
        // Increasing priority. Unknown is inferred only from missing data.
        public enum Grade { Accept, Repair, Unknown, Reject }
        public enum Basis { MissingTable, NoDefects, Defects }

        public readonly struct Result
        {
            public readonly string Id;
            public readonly Grade Decision;
            public readonly Basis Reason;
            public readonly IReadOnlyList<(string Defect, Grade Decision)> Details;

            internal Result(string id, Grade decision, Basis reason,
                IReadOnlyList<(string, Grade)> details)
            {
                Id = id;
                Decision = decision;
                Reason = reason;
                Details = details;
            }
        }

        public static (CargoFit.Verdict Fit, IReadOnlyList<Result> Items) Check(
            CargoFit.Feature? declared, string point,
            IReadOnlyList<(string Id, string Type, string[] Defects)> crates,
            IReadOnlyList<(string Point, string Type, (string Defect, Grade Decision)[] Rules)> tables)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Array.Empty<Result>());

            ValidateId(point);
            if (crates == null) throw new ArgumentNullException(nameof(crates));
            if (tables == null) throw new ArgumentNullException(nameof(tables));

            var byType = new Dictionary<string, Dictionary<string, Grade>>(StringComparer.Ordinal);
            foreach (var table in tables)
            {
                ValidateId(table.Point);
                if (!StringComparer.Ordinal.Equals(point, table.Point)) continue;
                ValidateId(table.Type);
                if (table.Rules == null) throw new ArgumentException("Missing rules.", nameof(tables));
                var rules = new Dictionary<string, Grade>(StringComparer.Ordinal);
                foreach (var rule in table.Rules)
                {
                    ValidateId(rule.Defect);
                    if (rule.Decision != Grade.Accept && rule.Decision != Grade.Repair &&
                        rule.Decision != Grade.Reject)
                        throw new ArgumentException("Invalid defect rule.", nameof(tables));
                    rules.Add(rule.Defect, rule.Decision);
                }
                byType.Add(table.Type, rules);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<Result>();
            foreach (var crate in crates)
            {
                ValidateId(crate.Id);
                ValidateId(crate.Type);
                if (!seen.Add(crate.Id)) throw new ArgumentException("Duplicate crate.", nameof(crates));
                if (crate.Defects == null) throw new ArgumentException("Missing defects.", nameof(crates));

                bool found = byType.TryGetValue(crate.Type, out var rules);
                var decision = found ? Grade.Accept : Grade.Unknown;
                var details = new List<(string Defect, Grade Decision)>();
                foreach (string defect in crate.Defects)
                {
                    ValidateId(defect);
                    if (!found) continue;
                    if (!rules.TryGetValue(defect, out var grade)) grade = Grade.Unknown;
                    details.Add((defect, grade));
                    if (grade > decision) decision = grade;
                }
                details.Sort((a, b) => StringComparer.Ordinal.Compare(a.Defect, b.Defect));
                var reason = !found ? Basis.MissingTable :
                    details.Count == 0 ? Basis.NoDefects : Basis.Defects;
                results.Add(new Result(crate.Id, decision, reason, details.AsReadOnly()));
            }
            results.Sort((a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
            return (fit, results.AsReadOnly());
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Empty ID.", nameof(id));
        }
    }
}
