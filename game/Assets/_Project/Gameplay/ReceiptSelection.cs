using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Shared across skin changes. Only profile-bound receipts can be selected.</summary>
    public sealed class ReceiptSelection
    {
        public Guid ProfileId { get; private set; }
        public Guid DeliveryId { get; private set; }

        public void Select(DeliveryReceipt receipt)
        {
            if (receipt.ProfileId == Guid.Empty || receipt.DeliveryId == Guid.Empty)
            {
                Clear();
                return;
            }

            ProfileId = receipt.ProfileId;
            DeliveryId = receipt.DeliveryId;
        }

        public void Clear()
        {
            ProfileId = Guid.Empty;
            DeliveryId = Guid.Empty;
        }

        /// <summary>Resolve against the rebuilt list. A missing receipt clears selection and returns -1.</summary>
        public int RestoreIndex(IReadOnlyList<DeliveryReceipt> sortedReceipts)
        {
            if (ProfileId == Guid.Empty) return -1;

            if (sortedReceipts != null)
            {
                for (int i = 0; i < sortedReceipts.Count; i++)
                {
                    var receipt = sortedReceipts[i];
                    if (receipt.ProfileId == ProfileId && receipt.DeliveryId == DeliveryId)
                        return i;
                }
            }

            Clear();
            return -1;
        }
    }
}
