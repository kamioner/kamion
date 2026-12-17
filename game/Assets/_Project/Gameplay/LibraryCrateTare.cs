using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryCrateTare
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Success }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long GrossGrams;
            public readonly long TareGrams;
            public readonly IReadOnlyList<long> CopyGrams;

            public Crate(string id, long grossGrams, long tareGrams, IReadOnlyList<long> copyGrams)
            {
                Id = id;
                GrossGrams = grossGrams;
                TareGrams = tareGrams;
                CopyGrams = copyGrams;
            }
        }

        // An empty batch has no measurement to assess. An empty reweigh list is a success.
        public static (Status Outcome, IReadOnlyDictionary<string, long> DeviationsGrams,
            IReadOnlyList<string> ReweighIds) Check(CargoFit.Feature? declared,
            IReadOnlyList<Crate> crates, long toleranceGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return Empty(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return Empty(Status.Incompatible);
            if (crates == null || toleranceGrams < 0) return Empty(Status.InvalidData);
            if (crates.Count == 0) return Empty(Status.NoSolution);

            var deviations = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || deviations.ContainsKey(crate.Id) ||
                    crate.GrossGrams < 0 || crate.TareGrams < 0 || crate.CopyGrams == null)
                    return Empty(Status.InvalidData);

                long expected = crate.TareGrams;
                foreach (long grams in crate.CopyGrams)
                {
                    if (grams < 0 || grams > long.MaxValue - expected)
                        return Empty(Status.InvalidData);
                    expected += grams;
                }
                deviations.Add(crate.Id, crate.GrossGrams - expected);
            }

            var reweigh = new List<string>();
            foreach (var pair in deviations)
                if (Math.Abs(pair.Value) > toleranceGrams)
                    reweigh.Add(pair.Key);

            return (Status.Success, deviations, reweigh);
        }

        private static (Status, IReadOnlyDictionary<string, long>, IReadOnlyList<string>) Empty(Status status)
            => (status, new Dictionary<string, long>(StringComparer.Ordinal), Array.Empty<string>());
    }
}
