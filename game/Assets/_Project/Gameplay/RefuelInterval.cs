using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public readonly struct RefuelInterval
    {
        public Guid ReceiptId { get; }
        public long? SecondsSincePrevious { get; }

        RefuelInterval(Guid receiptId, long? secondsSincePrevious)
        {
            ReceiptId = receiptId;
            SecondsSincePrevious = secondsSincePrevious;
        }

        /// <summary>One company's receipts in simulation order. Only the first lacks a predecessor.</summary>
        public static IReadOnlyList<RefuelInterval> Calculate(IEnumerable<FuelLedger.Receipt> receipts)
        {
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));

            var unique = new Dictionary<Guid, FuelLedger.Receipt>();
            foreach (var receipt in receipts)
            {
                if (receipt == null) throw new ArgumentException("Missing receipt.", nameof(receipts));
                if (!unique.TryGetValue(receipt.ReceiptId, out var existing))
                {
                    unique.Add(receipt.ReceiptId, receipt);
                    continue;
                }

                if (existing.SimulationSeconds != receipt.SimulationSeconds ||
                    existing.DeliveryId != receipt.DeliveryId || existing.Litres != receipt.Litres ||
                    existing.PricePerLitre != receipt.PricePerLitre)
                    throw new ArgumentException("Conflicting receipts for the same ID.", nameof(receipts));
            }

            var result = new List<RefuelInterval>(unique.Count);
            long? previous = null;
            foreach (var receipt in unique.Values.OrderBy(r => r.SimulationSeconds).ThenBy(r => r.ReceiptId))
            {
                result.Add(new RefuelInterval(receipt.ReceiptId, receipt.SimulationSeconds - previous));
                previous = receipt.SimulationSeconds;
            }
            return result.AsReadOnly();
        }
    }
}
