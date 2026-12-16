using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>First settlements that count towards a client's offer, in payment order.</summary>
    public sealed class ClientUnlockEvidence
    {
        public IReadOnlyList<Guid> DeliveryIds { get; }
        public int Remaining { get; }

        /// <summary>The payment that reached a positive threshold, if any.</summary>
        public Guid? UnlockingDeliveryId =>
            Remaining == 0 && DeliveryIds.Count > 0 ? DeliveryIds[DeliveryIds.Count - 1] : (Guid?)null;

        public ClientUnlockEvidence(DeliveryLedger.Snapshot snapshot,
            IReadOnlyDictionary<string, string> clientByDefinition, string clientId, int threshold)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (clientByDefinition == null) throw new ArgumentNullException(nameof(clientByDefinition));
            if (string.IsNullOrWhiteSpace(clientId)) throw new ArgumentException("Missing client ID.", nameof(clientId));
            if (threshold < 0) throw new ArgumentOutOfRangeException(nameof(threshold));

            var ids = new List<Guid>();
            var seen = new HashSet<Guid>();
            foreach (var delivery in snapshot.Deliveries)
            {
                if (ids.Count == threshold) break;
                if (delivery.Payment.HasValue
                    && clientByDefinition.TryGetValue(delivery.DefinitionId, out var client)
                    && string.Equals(client, clientId, StringComparison.Ordinal)
                    && seen.Add(delivery.Id))
                    ids.Add(delivery.Id);
            }

            DeliveryIds = ids.AsReadOnly();
            Remaining = threshold - ids.Count;
        }
    }
}
