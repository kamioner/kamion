using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Rebuild for each ledger or settings change. Destinations use stable definition IDs.</summary>
    public sealed class CustomerOffers
    {
        readonly Dictionary<string, int> counts = new(StringComparer.Ordinal);
        readonly int threshold;

        public CustomerOffers(DeliveryLedger.Snapshot snapshot, CompanyDirectory directory,
            IReadOnlyDictionary<string, CompanyDirectory.Gate> destinations, EconomySettings settings)
        {
            if (directory == null) throw new ArgumentNullException(nameof(directory));
            if (destinations == null) throw new ArgumentNullException(nameof(destinations));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            threshold = settings.PaidDeliveriesForNewOffers;

            var clients = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in destinations)
            {
                var gate = pair.Value;
                if (gate != null && directory.TryGetGate(gate.RegionId, gate.CompanyId, gate.GateId, out var entry))
                    clients.Add(pair.Key, entry.CompanyId);
            }

            // DeliveryLedger enforces unique GUIDs on read and settles each GUID once.
            foreach (var row in new PaidClients(snapshot, clients).Clients)
                counts.Add(row.ClientId, row.DeliveryCount);
        }

        public int PaidCount(string companyId) => counts.TryGetValue(companyId, out int count) ? count : 0;

        public bool IsUnlocked(string companyId) => PaidCount(companyId) >= threshold;
    }
}
