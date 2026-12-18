using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitSeal
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Compared }
        public enum Finding { Match, MissingReading, OtherCrateSeal, UnknownSeal, ExtraCrate }

        // A missing reading is represented by an absent row. Repeated observed
        // seals on different crates are evidence and must survive comparison.
        public static (Outcome Status, IReadOnlyDictionary<string, Finding> ByCrate) Compare(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Crate, string Seal)> manifest,
            IReadOnlyList<(string Crate, string Seal)> readings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);
            if (manifest == null || readings == null || manifest.Count < 0 || readings.Count < 0)
                return (Outcome.InvalidInput, null);

            var expected = new Dictionary<string, string>(StringComparer.Ordinal);
            var seals = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (crate, seal) in manifest)
            {
                if (string.IsNullOrWhiteSpace(crate) || string.IsNullOrWhiteSpace(seal) ||
                    !expected.TryAdd(crate, seal) || !seals.Add(seal))
                    return (Outcome.InvalidInput, null);
            }

            var result = new SortedDictionary<string, Finding>(StringComparer.Ordinal);
            foreach (var (crate, seal) in readings)
            {
                if (string.IsNullOrWhiteSpace(crate) || string.IsNullOrWhiteSpace(seal) ||
                    result.ContainsKey(crate))
                    return (Outcome.InvalidInput, null);

                if (!expected.TryGetValue(crate, out var original))
                    result.Add(crate, Finding.ExtraCrate);
                else if (seal == original)
                    result.Add(crate, Finding.Match);
                else
                    result.Add(crate, seals.Contains(seal) ? Finding.OtherCrateSeal : Finding.UnknownSeal);
            }

            foreach (var crate in expected.Keys)
            {
                if (result.ContainsKey(crate)) continue;
                if (result.Count == int.MaxValue) return (Outcome.InvalidInput, null);
                result.Add(crate, Finding.MissingReading);
            }

            // Only two empty inputs leave no crate to classify.
            if (result.Count == 0) return (Outcome.NoSolution, null);
            return (Outcome.Compared, result);
        }
    }
}
