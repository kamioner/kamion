using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeLabelSwap
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string CurrentLabel;
            public readonly string TargetLabel;

            public Crate(string id, string currentLabel, string targetLabel)
            {
                Id = id;
                CurrentLabel = currentLabel;
                TargetLabel = targetLabel;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<IReadOnlyList<string>> Cycles { get; }
            public int MinimumSwaps { get; }

            internal Plan(List<IReadOnlyList<string>> cycles, int minimumSwaps)
            {
                Cycles = cycles.AsReadOnly();
                MinimumSwaps = minimumSwaps;
            }
        }

        // Invalid manifests throw only after the pallet check succeeds.
        public static (CargoFit.Verdict Status, Plan Result) Analyze(
            CargoFit.Feature? declared, IReadOnlyList<Crate> crates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (crates == null) throw new ArgumentNullException(nameof(crates));

            var current = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var destination = new Dictionary<string, string>(StringComparer.Ordinal);
            var labels = new HashSet<string>(StringComparer.Ordinal);
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) ||
                    string.IsNullOrWhiteSpace(crate.CurrentLabel) ||
                    string.IsNullOrWhiteSpace(crate.TargetLabel))
                    throw new ArgumentException("Missing crate or label ID.", nameof(crates));

                if (!labels.Add(crate.CurrentLabel))
                    throw new ArgumentException("Duplicate current label.", nameof(crates));
                current.Add(crate.Id, crate.CurrentLabel);
                destination.Add(crate.TargetLabel, crate.Id);
            }

            if (!labels.SetEquals(destination.Keys))
                throw new ArgumentException("Current and target label sets differ.", nameof(crates));

            var cycles = new List<IReadOnlyList<string>>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            int swaps = 0;
            // Each edge points to the crate that should receive the current label.
            foreach (var start in current.Keys)
            {
                if (visited.Contains(start) || destination[current[start]] == start) continue;

                var cycle = new List<string>();
                string id = start;
                do
                {
                    visited.Add(id);
                    cycle.Add(id);
                    id = destination[current[id]];
                } while (id != start);

                cycles.Add(cycle.AsReadOnly());
                // A swap splits at most one cycle. Swapping the first crate with
                // each subsequent crate in order attains this bound.
                swaps = checked(swaps + (cycle.Count - 1));
            }
            return (fit.Status, new Plan(cycles, swaps));
        }
    }
}
