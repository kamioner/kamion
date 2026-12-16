using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    /// <summary>Withdrawals observed during ramp closures, without inferring their cause.</summary>
    public sealed class RampLossGroups
    {
        public IReadOnlyDictionary<string, IReadOnlyList<string>> OfferIdsByRamp { get; }
        public IReadOnlyList<string> IncompleteOfferIds { get; }

        /// <summary>Use one snapshot comparison. Each list preserves first occurrence order.</summary>
        public RampLossGroups(IEnumerable<RampWithdrawal> withdrawals)
        {
            if (withdrawals == null) throw new ArgumentNullException(nameof(withdrawals));

            var groups = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var seen = new HashSet<(string RampId, string OfferId)>();
            var incomplete = new List<string>();
            var seenIncomplete = new HashSet<string>(StringComparer.Ordinal);

            foreach (var row in withdrawals)
            {
                if (string.IsNullOrWhiteSpace(row.OfferId)) continue;
                var coincidence = row.CoincidesWithClosure;
                if (!coincidence.HasValue)
                {
                    if (seenIncomplete.Add(row.OfferId)) incomplete.Add(row.OfferId);
                    continue;
                }

                if (!coincidence.Value || !seen.Add((row.RampId, row.OfferId))) continue;
                if (!groups.TryGetValue(row.RampId, out var ids))
                    groups.Add(row.RampId, ids = new List<string>());
                ids.Add(row.OfferId);
            }

            var result = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            foreach (var group in groups)
                result.Add(group.Key, group.Value.AsReadOnly());
            OfferIdsByRamp = new ReadOnlyDictionary<string, IReadOnlyList<string>>(result);
            IncompleteOfferIds = incomplete.AsReadOnly();
        }
    }
}
