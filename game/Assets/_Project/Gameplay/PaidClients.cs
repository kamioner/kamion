using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Paid deliveries grouped by client, most recent payment first.</summary>
    public sealed class PaidClients
    {
        public readonly struct Row
        {
            public string ClientId { get; }
            public int DeliveryCount { get; }
            public decimal TotalPln { get; }
            public decimal LastPaymentPln { get; }

            internal Row(string clientId, int deliveryCount, decimal totalPln, decimal lastPaymentPln)
            {
                ClientId = clientId;
                DeliveryCount = deliveryCount;
                TotalPln = totalPln;
                LastPaymentPln = lastPaymentPln;
            }
        }

        public IReadOnlyList<Row> Clients { get; }
        public IReadOnlyList<DeliveryLedger.Delivery> Orphans { get; }

        /// <summary>Unmapped paid deliveries for an exact definition ID, newest payment first.</summary>
        public IReadOnlyList<DeliveryLedger.Delivery> OrphansForDefinition(string definitionId)
        {
            var matches = new List<DeliveryLedger.Delivery>();
            foreach (var delivery in Orphans)
            {
                if (string.Equals(delivery.DefinitionId, definitionId, StringComparison.Ordinal))
                    matches.Add(delivery);
            }
            return matches.AsReadOnly();
        }

        public PaidClients(DeliveryLedger.Snapshot snapshot,
            IReadOnlyDictionary<string, string> clientByDefinition)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (clientByDefinition == null) throw new ArgumentNullException(nameof(clientByDefinition));

            var rows = new List<Row>();
            var positions = new Dictionary<string, int>(StringComparer.Ordinal);
            var orphans = new List<DeliveryLedger.Delivery>();
            var deliveries = snapshot.Deliveries;
            // ConfirmUnload appends the settled entry. First encounter in reverse fixes rank.
            for (int i = deliveries.Count - 1; i >= 0; i--)
            {
                var delivery = deliveries[i];
                if (!delivery.Payment.HasValue) continue;
                if (!clientByDefinition.TryGetValue(delivery.DefinitionId, out var client)
                    || string.IsNullOrWhiteSpace(client))
                {
                    orphans.Add(delivery);
                    continue;
                }

                if (positions.TryGetValue(client, out int index))
                {
                    var row = rows[index];
                    rows[index] = new Row(client, row.DeliveryCount + 1, row.TotalPln + delivery.Payment.Value, row.LastPaymentPln);
                }
                else
                {
                    positions.Add(client, rows.Count);
                    rows.Add(new Row(client, 1, delivery.Payment.Value, delivery.Payment.Value));
                }
            }

            Clients = rows.AsReadOnly();
            Orphans = orphans.AsReadOnly();
        }
    }
}
