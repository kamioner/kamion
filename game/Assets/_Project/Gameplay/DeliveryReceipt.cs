using System;

namespace Game.Gameplay
{
    /// <summary>Settlement of one delivery at the time the ledger was read.</summary>
    public readonly struct DeliveryReceipt
    {
        public enum Status { UnknownDelivery, Pending, Paid }

        public Guid DeliveryId { get; }
        public Status State { get; }
        public decimal? Payment { get; }

        DeliveryReceipt(Guid id, DeliveryLedger.Delivery delivery)
        {
            DeliveryId = id;
            Payment = delivery?.Payment;
            State = delivery == null ? Status.UnknownDelivery
                : Payment.HasValue ? Status.Paid : Status.Pending;
        }

        public static DeliveryReceipt Find(DeliveryLedger.Snapshot snapshot, Guid deliveryId)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));

            var deliveries = snapshot.Deliveries;
            for (int i = 0; i < deliveries.Count; i++)
            {
                var delivery = deliveries[i];
                if (delivery.Id == deliveryId)
                    return new DeliveryReceipt(deliveryId, delivery);
            }
            return new DeliveryReceipt(deliveryId, null);
        }
    }
}
