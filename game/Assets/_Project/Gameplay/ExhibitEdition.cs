using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitEdition
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Selected }

        public readonly struct Variant
        {
            public readonly string Id;
            public readonly string[] Exhibits;
            public readonly string[] Crates;

            public Variant(string id, string[] exhibits, string[] crates)
            {
                Id = id;
                Exhibits = exhibits;
                Crates = crates;
            }
        }

        // IDs denote individual objects. Return each crate once, in first occurrence order.
        public static (Outcome Status, string Id, IReadOnlyList<string> Crates) Select(
            CargoFit.Feature? declared, Variant[] variants, string[] availableCrates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return Empty(Outcome.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return Empty(Outcome.Incompatible);
            if (variants == null || !TryIndex(availableCrates, out var available))
                return Empty(Outcome.InvalidInput);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Variant best = default;
            int bestCount = -1;
            foreach (var variant in variants)
            {
                if (string.IsNullOrWhiteSpace(variant.Id) || !ids.Add(variant.Id) ||
                    !TryIndex(variant.Exhibits, out var exhibits) ||
                    !TryIndex(variant.Crates, out var required))
                    return Empty(Outcome.InvalidInput);

                if (!required.IsSubsetOf(available)) continue;
                // Count is bounded by the input array length. No score arithmetic.
                if (exhibits.Count > bestCount || (exhibits.Count == bestCount &&
                    string.CompareOrdinal(variant.Id, best.Id) < 0))
                {
                    best = variant;
                    bestCount = exhibits.Count;
                }
            }

            if (bestCount < 0) return Empty(Outcome.NoSolution);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            return (Outcome.Selected, best.Id, Array.FindAll(best.Crates, seen.Add));
        }

        private static bool TryIndex(string[] values, out HashSet<string> index)
        {
            index = new HashSet<string>(StringComparer.Ordinal);
            if (values == null) return false;
            foreach (string value in values)
            {
                if (string.IsNullOrWhiteSpace(value)) return false;
                index.Add(value);
            }
            return true;
        }

        private static (Outcome, string, IReadOnlyList<string>) Empty(Outcome status)
            => (status, null, Array.Empty<string>());
    }
}
