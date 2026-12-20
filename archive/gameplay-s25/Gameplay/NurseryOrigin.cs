using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryOrigin
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // All identifiers are ordinal. An empty allowlist permits no batches.
        public static (Status Outcome, IReadOnlyList<string> BatchIds, long TotalUnits) Select(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Species, string Origin)> allowed,
            IReadOnlyList<(string Id, string Species, string Origin, long Units)> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return Empty(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return Empty(Status.Incompatible);
            if (allowed == null || batches == null)
                return Empty(Status.InvalidInput);

            var pairs = new HashSet<(string Species, string Origin)>();
            foreach (var pair in allowed)
            {
                if (!ValidPair(pair.Species, pair.Origin))
                    return Empty(Status.InvalidInput);
                pairs.Add(pair);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var ids = new List<string>();
            long total = 0;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !seen.Add(batch.Id) ||
                    !ValidPair(batch.Species, batch.Origin) || batch.Units <= 0)
                    return Empty(Status.InvalidInput);

                if (!pairs.Contains((batch.Species, batch.Origin)))
                    continue;
                if (batch.Units > long.MaxValue - total)
                    return Empty(Status.InvalidInput);

                total += batch.Units;
                ids.Add(batch.Id);
            }

            if (ids.Count == 0)
                return Empty(Status.NoSolution);

            ids.Sort(StringComparer.Ordinal);
            return (Status.Success, ids.AsReadOnly(), total);
        }

        private static bool ValidPair(string species, string origin) =>
            !string.IsNullOrWhiteSpace(species) && !string.IsNullOrWhiteSpace(origin);

        private static (Status, IReadOnlyList<string>, long) Empty(Status status) =>
            (status, Array.Empty<string>(), 0L);
    }
}
