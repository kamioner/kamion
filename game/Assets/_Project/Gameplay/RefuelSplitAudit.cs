using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    /// <summary>Multiple purchases in one delivery second are informational.</summary>
    public static class RefuelSplitAudit
    {
        public sealed class Group
        {
            public Guid DeliveryId { get; }
            public long SimulationSeconds { get; }
            public IReadOnlyList<Guid> ReceiptIds { get; }
            public decimal Litres { get; }
            public decimal Cost { get; }

            internal Group(Guid deliveryId, long seconds, IEnumerable<FuelLedger.Receipt> receipts)
            {
                DeliveryId = deliveryId;
                SimulationSeconds = seconds;
                var ids = new List<Guid>();
                foreach (var receipt in receipts)
                {
                    ids.Add(receipt.ReceiptId);
                    Litres += receipt.Litres;
                    Cost += receipt.Cost;
                }
                ReceiptIds = ids.AsReadOnly();
            }
        }

        // GroupBy preserves first occurrence order for both groups and their members.
        public static IReadOnlyList<Group> Calculate(IEnumerable<FuelLedger.Receipt> receipts)
        {
            return receipts.GroupBy(r => (r.DeliveryId, r.SimulationSeconds))
                .Select(g => (g.Key, Items: g.GroupBy(r => r.ReceiptId).Select(ids => ids.First()).ToList()))
                .Where(g => g.Items.Count > 1)
                .Select(g => new Group(g.Key.DeliveryId, g.Key.SimulationSeconds, g.Items))
                .ToList().AsReadOnly();
        }
    }
}
