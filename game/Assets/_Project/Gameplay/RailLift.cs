using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailLift
    {
        public enum Outcome { MissingData, CargoIncompatible, InvalidInput, NoCommonMethod, Selected }

        // Lower non-negative rank wins. Unranked methods follow all ranked ones.
        // Null means missing data, an empty collection is an explicit declaration.
        public static (Outcome Status, string MethodId) Select(
            CargoFit.Feature? declared, IReadOnlyList<string> trailer,
            IReadOnlyList<string> origin, IReadOnlyList<string> destination,
            IReadOnlyList<(string Id, int Rank)> preferences)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.MissingData, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.CargoIncompatible, null);
            if (trailer == null || origin == null || destination == null || preferences == null)
                return (Outcome.MissingData, null);

            if (!TryMethods(trailer, out var common) || !TryMethods(origin, out var from) ||
                !TryMethods(destination, out var to))
                return (Outcome.InvalidInput, null);

            var ranks = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var preference in preferences)
            {
                if (!ValidId(preference.Id) || preference.Rank < 0 || ranks.ContainsKey(preference.Id))
                    return (Outcome.InvalidInput, null);
                ranks.Add(preference.Id, preference.Rank);
            }

            common.IntersectWith(from);
            common.IntersectWith(to);
            string best = null;
            long bestRank = long.MaxValue;
            foreach (string id in common)
            {
                long rank = ranks.TryGetValue(id, out int value) ? value : long.MaxValue;
                if (best == null || rank < bestRank ||
                    (rank == bestRank && string.CompareOrdinal(id, best) < 0))
                {
                    best = id;
                    bestRank = rank;
                }
            }

            return best == null ? (Outcome.NoCommonMethod, null) : (Outcome.Selected, best);
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        static bool TryMethods(IReadOnlyList<string> ids, out HashSet<string> methods)
        {
            methods = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (!ValidId(id) || !methods.Add(id)) return false;
            return true;
        }
    }
}
