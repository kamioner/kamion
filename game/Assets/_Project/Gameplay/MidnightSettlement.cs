using System;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Gameplay
{
    public static class MidnightSettlement
    {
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
