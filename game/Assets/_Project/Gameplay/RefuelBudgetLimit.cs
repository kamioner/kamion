using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RefuelBudgetLimit
    {
        /// <summary>Reads one company's receipts in supplied order. Returns null within budget.</summary>
        public static (Guid ReceiptId, decimal ExcessPln)? FindFirstExcess(
            IEnumerable<FuelLedger.Receipt> receipts, decimal limitPln)
        {
            if (limitPln < 0m) throw new ArgumentOutOfRangeException(nameof(limitPln));
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));

            decimal remaining = limitPln;
            foreach (var receipt in receipts)
            {
                remaining -= receipt.Cost;
                if (remaining < 0m) return (receipt.ReceiptId, -remaining);
            }
            return null;
        }
    }
}
