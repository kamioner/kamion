using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiarySeal
    {
        public readonly struct Pair
        {
            public readonly string Drum;
            public readonly string Seal;

            public Pair(string drum, string seal)
            {
                Drum = drum;
                Seal = seal;
            }
        }

        public sealed class Report
        {
            public CargoFit.Verdict Fit { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<Pair> Substitutions { get; }
            public IReadOnlyList<string> SharedSeals { get; }
            public IReadOnlyList<string> ConflictingDrums { get; }
            public bool Passed => Fit == CargoFit.Verdict.Compatible &&
                Missing.Count == 0 && Foreign.Count == 0 && Substitutions.Count == 0 &&
                SharedSeals.Count == 0 && ConflictingDrums.Count == 0;

            internal Report(CargoFit.Verdict fit, List<string> missing = null,
                List<string> foreign = null, List<Pair> substitutions = null,
                List<string> shared = null, List<string> conflicts = null)
            {
                Fit = fit;
                Missing = missing?.ToArray() ?? Array.Empty<string>();
                Foreign = foreign?.ToArray() ?? Array.Empty<string>();
                Substitutions = substitutions?.ToArray() ?? Array.Empty<Pair>();
                SharedSeals = shared?.ToArray() ?? Array.Empty<string>();
                ConflictingDrums = conflicts?.ToArray() ?? Array.Empty<string>();
            }
        }

        // Invalid definitions throw. A failed inspection returns all observed discrepancies.
        public static Report Check(CargoFit.Feature? declared, IEnumerable<Pair> manifest,
            IEnumerable<Pair> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return new Report(fit);
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var ordinal = StringComparer.Ordinal;
            var expected = new SortedDictionary<string, string>(ordinal);
            var assigned = new HashSet<string>(ordinal);
            foreach (var pair in manifest)
            {
                Validate(pair, nameof(manifest));
                if (expected.ContainsKey(pair.Drum) || !assigned.Add(pair.Seal))
                    throw new ArgumentException("Duplicate drum or seal.", nameof(manifest));
                expected.Add(pair.Drum, pair.Seal);
            }

            var observed = new SortedDictionary<string, SortedSet<string>>(ordinal);
            foreach (var pair in scans)
            {
                Validate(pair, nameof(scans));
                if (!observed.TryGetValue(pair.Drum, out var seals))
                    observed.Add(pair.Drum, seals = new SortedSet<string>(ordinal));
                seals.Add(pair.Seal);
            }

            var missing = new List<string>();
            foreach (var drum in expected.Keys)
                if (!observed.ContainsKey(drum)) missing.Add(drum);

            var foreign = new List<string>();
            var substitutions = new List<Pair>();
            var conflicts = new List<string>();
            var seen = new HashSet<string>(ordinal);
            var shared = new SortedSet<string>(ordinal);
            foreach (var entry in observed)
            {
                bool known = expected.TryGetValue(entry.Key, out var required);
                if (!known) foreign.Add(entry.Key);
                if (entry.Value.Count > 1) conflicts.Add(entry.Key);
                // Each seal occurs at most once per drum, including foreign drums.
                foreach (var seal in entry.Value)
                {
                    if (!seen.Add(seal)) shared.Add(seal);
                    if (known && seal != required) substitutions.Add(new Pair(entry.Key, seal));
                }
            }
            return new Report(fit, missing, foreign, substitutions, new List<string>(shared), conflicts);
        }

        private static void Validate(Pair pair, string parameter)
        {
            if (string.IsNullOrWhiteSpace(pair.Drum) || string.IsNullOrWhiteSpace(pair.Seal))
                throw new ArgumentException("Drum and seal IDs are required.", parameter);
        }
    }
}
