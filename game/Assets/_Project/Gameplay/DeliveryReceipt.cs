using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Settlement of one delivery at the time the ledger was read.</summary>
    public readonly struct DeliveryReceipt
    {
        public enum Status { UnknownDelivery, Pending, Paid, Abandoned }

        // Capture at acceptance, before a delayed callback can observe a different profile.
        public readonly struct Acceptance
        {
            public Guid ProfileId { get; }
            public Guid DeliveryId { get; }

            internal Acceptance(Guid profileId, Guid deliveryId)
            {
                ProfileId = profileId;
                DeliveryId = deliveryId;
            }
        }

        public Guid DeliveryId { get; }
        public Status State { get; }
        public decimal? Payment { get; }
        public decimal? MemoryBonus { get; }

        public readonly struct Visit
        {
            public string RegionId { get; }
            public string Label { get; }

            public Visit(string regionId, string label)
            {
                if (string.IsNullOrWhiteSpace(regionId)) throw new ArgumentException(nameof(regionId));
                if (string.IsNullOrWhiteSpace(label)) throw new ArgumentException(nameof(label));
                RegionId = regionId;
                Label = label;
            }
        }

        readonly IReadOnlyList<Visit> visits;
        public Guid ProfileId { get; }
        public IReadOnlyList<Visit> Visits => visits ?? Array.Empty<Visit>();

        // Issue once using the actual traversal. Ledger-only reads have no route evidence.
        public DeliveryReceipt WithRoute(Guid profileId, IEnumerable<Visit> traversal)
        {
            if (profileId == Guid.Empty) throw new ArgumentException(nameof(profileId));
            if (traversal == null) throw new ArgumentNullException(nameof(traversal));
            if (State == Status.UnknownDelivery || Visits.Count != 0)
                throw new InvalidOperationException("Cannot attach a route to this receipt.");

            var copy = new List<Visit>(traversal);
            if (copy.Count == 0 || copy.Exists(visit => visit.RegionId == null))
                throw new ArgumentException("Missing route visit.", nameof(traversal));
            return new DeliveryReceipt(this, profileId, copy);
        }

        DeliveryReceipt(DeliveryReceipt receipt, Guid profileId, List<Visit> traversal)
        {
            DeliveryId = receipt.DeliveryId;
            State = receipt.State;
            Payment = receipt.Payment;
            MemoryBonus = receipt.MemoryBonus;
            ProfileId = profileId;
            visits = traversal.AsReadOnly();
        }

        DeliveryReceipt(Guid id, DeliveryLedger.Delivery delivery)
        {
            ProfileId = Guid.Empty;
            visits = null;
            DeliveryId = id;
            Payment = delivery?.Payment;
            MemoryBonus = Payment.HasValue ? delivery.BonusGrosz / 100m : null;
            State = delivery == null ? Status.UnknownDelivery
                : delivery.IsAbandoned ? Status.Abandoned
                : Payment.HasValue ? Status.Paid : Status.Pending;
        }

        // A rolled-back return job can follow the paid checkpoint. Only bypass those
        // abandoned rows when the restored delivery itself is already settled.
        internal static DeliveryLedger.Delivery ForDock(DeliveryLedger.Snapshot snapshot, DeliveryFlow flow)
        {
            var entries = snapshot.Entries;
            int index = entries.Count - 1;
            if (flow?.Current == DeliveryFlow.Stage.Unloaded)
                while (index >= 0 && entries[index].IsAbandoned) index--;
            if (index < 0) return null;
            var latest = entries[index];
            if (flow == null) return latest;
            return latest.Id == flow.DeliveryId && latest.DefinitionId == flow.DefinitionId ? latest : null;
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
