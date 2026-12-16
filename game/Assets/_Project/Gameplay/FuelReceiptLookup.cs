using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FuelReceiptLookup
    {
        /// <summary>
        /// Returns false only for an invalid prefix (expected 1–32 hex digits in GUID N format).
        /// A valid prefix can yield zero or more receipts in input order.
        /// </summary>
        public static bool TryFind(IEnumerable<FuelLedger.Receipt> receipts, string prefix,
            out IReadOnlyList<FuelLedger.Receipt> matches)
        {
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));

            matches = Array.Empty<FuelLedger.Receipt>();
            if (string.IsNullOrEmpty(prefix) || prefix.Length > 32) return false;
            foreach (char digit in prefix)
                if (!Uri.IsHexDigit(digit)) return false;

            var found = new List<FuelLedger.Receipt>();
            foreach (var receipt in receipts)
                if (receipt.ReceiptId.ToString("N").StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    found.Add(receipt);

            matches = found.AsReadOnly();
            return true;
        }
    }
}
