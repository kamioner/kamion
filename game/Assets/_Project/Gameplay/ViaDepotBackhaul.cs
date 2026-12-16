using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>One loaded return per intermediate company in the supplied availability snapshot.</summary>
    public static class ViaDepotBackhaul
    {
        public static IReadOnlyList<(string DepotId, string FirstOfferId, string SecondOfferId)> Find(
            BackhaulIndex index, string deliveryCompanyId, string baseCompanyId, IEnumerable<string> depotIds)
        {
            if (index == null) throw new ArgumentNullException(nameof(index));
            if (depotIds == null) throw new ArgumentNullException(nameof(depotIds));

            var result = new List<(string, string, string)>();
            var seen = new HashSet<string>(StringComparer.Ordinal) { deliveryCompanyId, baseCompanyId };
            foreach (var depot in depotIds)
            {
                if (string.IsNullOrWhiteSpace(depot) || !seen.Add(depot)) continue;
                var first = index.Find(deliveryCompanyId, depot);
                var second = index.Find(depot, baseCompanyId);
                if (first.Count == 0 || second.Count == 0) continue;

                // Prefer the first outbound offer. If every return shares its ID,
                // only a different outbound ID can complete the pair.
                var back = FirstDifferent(second, first[0]);
                if (back != null)
                    result.Add((depot, first[0], back));
                else
                {
                    var outbound = FirstDifferent(first, second[0]);
                    if (outbound != null) result.Add((depot, outbound, second[0]));
                }
            }
            return result.AsReadOnly();
        }

        static string FirstDifferent(IReadOnlyList<string> offers, string excluded)
        {
            foreach (var id in offers)
                if (!string.Equals(id, excluded, StringComparison.Ordinal)) return id;
            return null;
        }
    }
}
