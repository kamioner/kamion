using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Snapshot of available offer IDs. Rebuild when availability changes.</summary>
    public sealed class BackhaulIndex
    {
        readonly Dictionary<(string Source, string Destination), IReadOnlyList<string>> routes = new();

        public BackhaulIndex(IEnumerable<(string OfferId, string SourceId, string DestinationId, bool Unlocked)> offers)
        {
            if (offers == null) throw new ArgumentNullException(nameof(offers));

            var groups = new Dictionary<(string, string), List<string>>();
            foreach (var offer in offers)
            {
                if (!offer.Unlocked) continue;
                if (string.IsNullOrWhiteSpace(offer.OfferId) || string.IsNullOrWhiteSpace(offer.SourceId)
                    || string.IsNullOrWhiteSpace(offer.DestinationId))
                    throw new ArgumentException("Missing offer or company ID", nameof(offers));

                var route = (offer.SourceId, offer.DestinationId);
                if (!groups.TryGetValue(route, out var ids))
                    groups.Add(route, ids = new List<string>());
                ids.Add(offer.OfferId);
            }

            foreach (var group in groups)
                routes.Add(group.Key, group.Value.AsReadOnly());
        }

        public IReadOnlyList<string> Find(string deliveryCompanyId, string baseCompanyId) =>
            routes.TryGetValue((deliveryCompanyId, baseCompanyId), out var ids)
                ? ids : Array.Empty<string>();
    }
}
