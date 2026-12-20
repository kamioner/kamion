using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileTare
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long GrossG;
            public readonly long TareG;
            public readonly IReadOnlyList<(string TypeId, long Count)> Contents;

            public Crate(string id, long grossG, long tareG, IReadOnlyList<(string TypeId, long Count)> contents)
            {
                Id = id;
                GrossG = grossG;
                TareG = tareG;
                Contents = contents;
            }
        }

        public sealed class Report
        {
            // In weighing order. Positive values mean excess mass.
            public IReadOnlyList<(string CrateId, long DifferenceG)> Differences { get; }
            public IReadOnlyList<string> OutsideTolerance { get; }

            internal Report(List<(string, long)> differences, List<string> outside)
            {
                Differences = differences.AsReadOnly();
                OutsideTolerance = outside.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Report Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<(string TypeId, long UnitG)> catalog,
            IReadOnlyList<Crate> crates, long toleranceG)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (crates == null) throw new ArgumentNullException(nameof(crates));
            if (toleranceG < 0) throw new ArgumentOutOfRangeException(nameof(toleranceG));

            var masses = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var type in catalog)
            {
                if (string.IsNullOrWhiteSpace(type.TypeId) || type.UnitG <= 0)
                    throw new ArgumentException("Invalid tile definition.", nameof(catalog));
                masses.Add(type.TypeId, type.UnitG);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var differences = new List<(string, long)>(crates.Count);
            var outside = new List<string>();
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !seen.Add(crate.Id))
                    throw new ArgumentException("Missing or duplicate crate ID.", nameof(crates));
                if (crate.GrossG < 0 || crate.TareG < 0 || crate.Contents == null)
                    throw new ArgumentException("Invalid mass or missing contents.", nameof(crates));

                long expectedG = crate.TareG;
                foreach (var item in crate.Contents)
                {
                    if (string.IsNullOrWhiteSpace(item.TypeId) || !masses.TryGetValue(item.TypeId, out long unitG))
                        throw new ArgumentException("Unknown tile type: " + item.TypeId, nameof(crates));
                    if (item.Count <= 0)
                        throw new ArgumentException("Tile count must be positive.", nameof(crates));
                    expectedG = checked(expectedG + unitG * item.Count);
                }

                long differenceG = crate.GrossG - expectedG;
                differences.Add((crate.Id, differenceG));
                if (Math.Abs(differenceG) > toleranceG) outside.Add(crate.Id);
            }
            return (fit.Status, new Report(differences, outside));
        }
    }
}
