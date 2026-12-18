using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraWorkshop
    {
        public readonly struct Repair
        {
            public readonly string CaseId;
            public readonly string Code;
            public readonly int Priority;

            public Repair(string caseId, string code, int priority)
            {
                CaseId = caseId;
                Code = code;
                Priority = priority;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Repair> Workshop { get; }
            public IReadOnlyList<string> Warehouse { get; }
            public IReadOnlyList<string> Review { get; }

            internal Plan(List<Repair> workshop, List<string> warehouse, List<string> review)
            {
                Workshop = workshop.AsReadOnly();
                Warehouse = warehouse.AsReadOnly();
                Review = review.AsReadOnly();
            }
        }

        // Higher numbers take precedence. Zero is a valid priority.
        public static (CargoFit.Verdict Status, Plan Plan) Evaluate(
            CargoFit.Feature? declared, IEnumerable<string> caseIds,
            IEnumerable<(string Code, int Priority)> rules,
            IEnumerable<(string CaseId, string Code)> reports)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (caseIds == null) throw new ArgumentNullException(nameof(caseIds));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (reports == null) throw new ArgumentNullException(nameof(reports));

            var faults = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (string id in caseIds)
            {
                RequireId(id, nameof(caseIds));
                faults.Add(id, new HashSet<string>(StringComparer.Ordinal));
            }

            var priorities = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var rule in rules)
            {
                RequireId(rule.Code, nameof(rules));
                if (rule.Priority < 0) throw new ArgumentOutOfRangeException(nameof(rules));
                priorities.Add(rule.Code, rule.Priority);
            }

            foreach (var report in reports)
            {
                RequireId(report.CaseId, nameof(reports));
                RequireId(report.Code, nameof(reports));
                if (!faults.TryGetValue(report.CaseId, out var codes))
                    throw new ArgumentException("Case absent from manifest.", nameof(reports));
                codes.Add(report.Code);
            }

            var workshop = new List<Repair>();
            var warehouse = new List<string>();
            var review = new List<string>();
            foreach (var entry in faults)
            {
                if (entry.Value.Count == 0)
                {
                    warehouse.Add(entry.Key);
                    continue;
                }

                Repair? best = null;
                foreach (string code in entry.Value)
                {
                    if (!priorities.TryGetValue(code, out int priority))
                    {
                        best = null;
                        break;
                    }
                    if (!best.HasValue || priority > best.Value.Priority ||
                        (priority == best.Value.Priority && string.CompareOrdinal(code, best.Value.Code) < 0))
                        best = new Repair(entry.Key, code, priority);
                }

                if (best.HasValue) workshop.Add(best.Value);
                else review.Add(entry.Key);
            }

            workshop.Sort((a, b) => a.Priority != b.Priority
                ? b.Priority.CompareTo(a.Priority)
                : string.CompareOrdinal(a.CaseId, b.CaseId));
            warehouse.Sort(StringComparer.Ordinal);
            review.Sort(StringComparer.Ordinal);
            return (verdict, new Plan(workshop, warehouse, review));
        }

        private static void RequireId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Expected a non-empty ID.", parameter);
        }
    }
}
