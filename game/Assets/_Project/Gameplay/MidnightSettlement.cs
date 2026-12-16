using System;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Gameplay
{
    public static class MidnightSettlement
    {
        // A trip may have several purchases and a payment. Only the receipt identifies
        // the debit for replay. The ledger links that receipt to its delivery.
        public static CashEvent FromConfirmed(FuelLedger.Receipt receipt)
        {
            if (receipt == null) throw new ArgumentNullException(nameof(receipt));
            return new CashEvent(receipt.ReceiptId, TimeSpan.FromSeconds(receipt.SimulationSeconds),
                -receipt.Cost);
        }

        /// <summary>
        /// Map a persisted payment using the simulation time of its original confirmation.
        /// DeliveryLedger stores no timestamp. On replay never substitute the current clock.
        /// Pass the full journal to CompanyDaySeries.Project when reading closed days.
        /// </summary>
        public static CashEvent FromConfirmed(DeliveryLedger.Delivery delivery, TimeSpan confirmedAt)
        {
            if (delivery == null) throw new ArgumentNullException(nameof(delivery));
            if (!delivery.Payment.HasValue)
                throw new ArgumentException("Delivery has no confirmed payment.", nameof(delivery));
            if (confirmedAt < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(confirmedAt));

            return new CashEvent(delivery.Id, confirmedAt, delivery.Payment.Value);
        }
    }
}
