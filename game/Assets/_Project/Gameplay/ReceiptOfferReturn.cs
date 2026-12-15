using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Read-only navigation target for a paid receipt. Rebuild whenever the receipt opens.</summary>
    public sealed class ReceiptOfferReturn
    {
        public string CompanyId { get; }
        public IReadOnlyList<string> AvailableDefinitionIds { get; }

        ReceiptOfferReturn(string companyId, List<string> ids)
        {
            CompanyId = companyId;
            AvailableDefinitionIds = ids.AsReadOnly();
        }

        // Supply the current scan, not the entire catalog. Preserve its display order.
        public static bool TryCreate(DeliveryReceipt receipt, DeliveryLedger.Snapshot active,
            CompanyDirectory directory, IReadOnlyDictionary<string, CompanyDirectory.Gate> destinations,
            EconomySettings settings, IEnumerable<string> availableDefinitionIds, out ReceiptOfferReturn action)
        {
            action = null;
            if (receipt.State != DeliveryReceipt.Status.Paid || active == null ||
                availableDefinitionIds == null) return false;

            string companyId = null;
            foreach (var delivery in active.Deliveries)
            {
                if (delivery.Id != receipt.DeliveryId) continue;
                if (delivery.Payment != receipt.Payment) return false;
                companyId = Recipient(delivery.DefinitionId);
                break;
            }

            if (companyId == null || !new CustomerOffers(active, directory, destinations, settings)
                    .IsUnlocked(companyId)) return false;

            var matches = new List<string>();
            foreach (var id in availableDefinitionIds)
                if (Recipient(id) == companyId) matches.Add(id);

            if (matches.Count == 0) return false;
            action = new ReceiptOfferReturn(companyId, matches);
            return true;

            string Recipient(string id)
            {
                if (string.IsNullOrWhiteSpace(id) || !destinations.TryGetValue(id, out var gate) ||
                    gate == null) return null;
                return directory.TryGetGate(gate.RegionId, gate.CompanyId, gate.GateId, out var entry)
                    ? entry.CompanyId : null;
            }
        }
    }
}
