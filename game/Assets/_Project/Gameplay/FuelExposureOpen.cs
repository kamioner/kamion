using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Koszty paliwa w PLN dla rejestrów jednej firmy.</summary>
    public sealed class FuelExposureOpen
    {
        public readonly struct Entry
        {
            public Guid DeliveryId { get; }
            public decimal Cost { get; }

            internal Entry(Guid deliveryId, decimal cost)
            {
                DeliveryId = deliveryId;
                Cost = cost;
            }
        }

        public IReadOnlyList<Entry> OpenDeliveries { get; }
        public decimal OpenCost { get; }
        public decimal UnmatchedCost { get; }

        public FuelExposureOpen(IReadOnlyList<DeliveryLedger.Delivery> deliveries,
            IReadOnlyList<FuelLedger.Receipt> receipts)
        {
            var costs = new Dictionary<Guid, decimal?>(deliveries.Count);
            // Null w indeksie oznacza kurs rozliczony lub porzucony, także przy płatności 0 PLN.
            foreach (var delivery in deliveries)
                costs.Add(delivery.Id, delivery.Payment.HasValue || delivery.IsAbandoned ? (decimal?)null : 0m);

            foreach (var receipt in receipts)
            {
                if (!costs.TryGetValue(receipt.DeliveryId, out var cost))
                    UnmatchedCost += receipt.Cost;
                else if (cost.HasValue)
                    costs[receipt.DeliveryId] = cost.Value + receipt.Cost;
            }

            var entries = new List<Entry>();
            foreach (var delivery in deliveries)
            {
                if (costs[delivery.Id] is decimal cost)
                {
                    entries.Add(new Entry(delivery.Id, cost));
                    OpenCost += cost;
                }
            }
            OpenDeliveries = entries.AsReadOnly();
        }
    }
}
