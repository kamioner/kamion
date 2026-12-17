using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Dowody dla szkód jednej dostawy. Każda reguła opisuje pełny zbiór rodzajów.</summary>
    public static class ReceiptEvidenceGap
    {
        public readonly struct Finding
        {
            public readonly string DamageId;
            public readonly string Cause;
            public readonly bool HasRule;
            public readonly IReadOnlyList<string> Missing;

            internal Finding(string damageId, string cause, bool hasRule, List<string> missing)
            {
                DamageId = damageId;
                Cause = cause;
                HasRule = hasRule;
                Missing = missing.AsReadOnly();
            }
        }

        // Brak reguły nie oznacza kompletu dowodów. Wynik zawiera też szkody kompletne.
        public static (CargoFit.Verdict Status, IReadOnlyList<Finding> Findings) Check(
            CargoFit.Feature? declared,
            IEnumerable<(string DamageId, string Cause)> damages,
            IEnumerable<(string Cause, string[] Required)> rules,
            IEnumerable<(string DamageId, string Kind)> attachments)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Array.Empty<Finding>());

            if (damages == null) throw new ArgumentNullException(nameof(damages));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (attachments == null) throw new ArgumentNullException(nameof(attachments));

            var ordinal = StringComparer.Ordinal;
            var required = new Dictionary<string, SortedSet<string>>(ordinal);
            foreach (var (cause, kinds) in rules)
            {
                Validate(cause, nameof(rules));
                if (kinds == null) throw new ArgumentException("Brak listy dowodów.", nameof(rules));
                var distinct = new SortedSet<string>(ordinal);
                foreach (string kind in kinds)
                {
                    Validate(kind, nameof(rules));
                    distinct.Add(kind);
                }
                required.Add(cause, distinct);
            }

            var cases = new SortedDictionary<string, (string Cause, HashSet<string> Present)>(ordinal);
            foreach (var (id, cause) in damages)
            {
                Validate(id, nameof(damages));
                Validate(cause, nameof(damages));
                cases.Add(id, (cause, new HashSet<string>(ordinal)));
            }

            foreach (var (id, kind) in attachments)
            {
                Validate(id, nameof(attachments));
                Validate(kind, nameof(attachments));
                if (!cases.TryGetValue(id, out var damage))
                    throw new ArgumentException("Załącznik bez szkody w dostawie.", nameof(attachments));
                damage.Present.Add(kind);
            }

            var findings = new List<Finding>();
            foreach (var entry in cases)
            {
                var damage = entry.Value;
                var missing = new List<string>();
                bool hasRule = required.TryGetValue(damage.Cause, out var kinds);
                if (hasRule)
                {
                    foreach (string kind in kinds)
                        if (!damage.Present.Contains(kind)) missing.Add(kind);
                }
                findings.Add(new Finding(entry.Key, damage.Cause, hasRule, missing));
            }
            return (fit.Status, findings.AsReadOnly());
        }

        static void Validate(string value, string parameter)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Pusty identyfikator.", parameter);
        }
    }
}
