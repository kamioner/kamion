using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryEditionSwap
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoMatch, Selected }

        // Availability is a snapshot supplied by the caller for this reservation.
        public readonly struct Copy
        {
            public readonly string Id;
            public readonly string EditionId;
            public readonly string Format;
            public readonly bool Available;
            public readonly bool InRepair;

            public Copy(string id, string editionId, string format, bool available, bool inRepair)
            {
                Id = id;
                EditionId = editionId;
                Format = format;
                Available = available;
                InRepair = inRepair;
            }
        }

        public static (Outcome Status, string CopyId, int? PreferenceIndex) Select(
            CargoFit.Feature? declared, IReadOnlyList<string> editions,
            string requiredFormat, IReadOnlyList<Copy> copies)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);

            if (editions == null || editions.Count == 0 || copies == null ||
                string.IsNullOrWhiteSpace(requiredFormat))
                return (Outcome.InvalidInput, null, null);

            var ranks = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < editions.Count; i++)
            {
                string edition = editions[i];
                if (string.IsNullOrWhiteSpace(edition) || !ranks.TryAdd(edition, i))
                    return (Outcome.InvalidInput, null, null);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            int bestRank = int.MaxValue;
            foreach (var copy in copies)
            {
                if (string.IsNullOrWhiteSpace(copy.Id) || !ids.Add(copy.Id) ||
                    string.IsNullOrWhiteSpace(copy.EditionId) || string.IsNullOrWhiteSpace(copy.Format))
                    return (Outcome.InvalidInput, null, null);

                if (!copy.Available || copy.InRepair || copy.Format != requiredFormat ||
                    !ranks.TryGetValue(copy.EditionId, out int rank))
                    continue;

                if (rank < bestRank || (rank == bestRank && string.CompareOrdinal(copy.Id, bestId) < 0))
                {
                    bestId = copy.Id;
                    bestRank = rank;
                }
            }

            if (bestId == null)
                return (Outcome.NoMatch, null, null);
            return (Outcome.Selected, bestId, bestRank);
        }
    }
}
