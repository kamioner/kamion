using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibrarySealScan
    {
        public enum Decision { NotChecked, InvalidData, Hold, Release }

        public readonly struct Pair
        {
            public readonly string Crate;
            public readonly string Seal;

            public Pair(string crate, string seal)
            {
                Crate = crate;
                Seal = seal;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Crate) && !string.IsNullOrWhiteSpace(Seal);
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Decision Status { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<(string Crate, string Expected, string Actual)> Mismatches { get; }
            public IReadOnlyList<string> SharedSeals { get; }

            internal Result(CargoFit.Verdict fit, Decision status,
                List<string> missing = null, List<string> foreign = null,
                List<(string, string, string)> mismatches = null, List<string> shared = null)
            {
                Fit = fit;
                Status = status;
                Missing = missing?.ToArray() ?? Array.Empty<string>();
                Foreign = foreign?.ToArray() ?? Array.Empty<string>();
                Mismatches = mismatches?.ToArray() ?? Array.Empty<(string, string, string)>();
                SharedSeals = shared?.ToArray() ?? Array.Empty<string>();
            }
        }

        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Pair> plan,
            IReadOnlyList<Pair> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Decision.NotChecked);
            if (plan == null || plan.Count <= 0 || scans == null || scans.Count < 0)
                return new Result(fit, Decision.InvalidData);

            // The manifest assigns one unique seal to each crate.
            var expected = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var plannedSeals = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pair in plan)
            {
                if (!pair.Valid || expected.ContainsKey(pair.Crate) || !plannedSeals.Add(pair.Seal))
                    return new Result(fit, Decision.InvalidData);
                expected.Add(pair.Crate, pair.Seal);
            }

            var observed = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var pair in scans)
            {
                if (!pair.Valid)
                    return new Result(fit, Decision.InvalidData);
                if (!observed.TryGetValue(pair.Crate, out var seals))
                    observed.Add(pair.Crate, seals = new SortedSet<string>(StringComparer.Ordinal));
                seals.Add(pair.Seal);
            }

            var missing = new List<string>();
            var foreign = new List<string>();
            var mismatches = new List<(string, string, string)>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var shared = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var crate in expected.Keys)
                if (!observed.ContainsKey(crate))
                    missing.Add(crate);

            foreach (var entry in observed)
            {
                bool known = expected.TryGetValue(entry.Key, out var planned);
                if (!known) foreign.Add(entry.Key);
                foreach (var seal in entry.Value)
                {
                    if (!seen.Add(seal)) shared.Add(seal);
                    if (known && seal != planned)
                        mismatches.Add((entry.Key, planned, seal));
                }
            }

            bool release = missing.Count == 0 && foreign.Count == 0 &&
                           mismatches.Count == 0 && shared.Count == 0;
            return new Result(fit, release ? Decision.Release : Decision.Hold,
                missing, foreign, mismatches, new List<string>(shared));
        }
    }
}
