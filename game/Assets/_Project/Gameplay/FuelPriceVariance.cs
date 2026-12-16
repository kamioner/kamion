using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Historical cost minus current valuation in PLN, in receipt order.</summary>
    public sealed class FuelPriceVariance
    {
        public readonly struct Row
        {
            public FuelLedger.Receipt Receipt { get; }
            public decimal Difference { get; }

            internal Row(FuelLedger.Receipt receipt, decimal referencePricePerLitre)
            {
                Receipt = receipt;
                Difference = receipt.Cost - receipt.Litres * referencePricePerLitre;
            }
        }

        public IReadOnlyList<Row> Rows { get; }
        public decimal TotalDifference { get; }

        FuelPriceVariance(List<Row> rows, decimal total)
        {
            Rows = rows.AsReadOnly();
            TotalDifference = total;
        }

        /// <summary>Pass FuelPricePerLitre from the current EconomySettings snapshot.</summary>
        public static FuelPriceVariance Calculate(IEnumerable<FuelLedger.Receipt> receipts,
            decimal referencePricePerLitre)
        {
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));
            if (referencePricePerLitre <= 0)
                throw new ArgumentOutOfRangeException(nameof(referencePricePerLitre));

            var rows = new List<Row>();
            decimal total = 0m;
            foreach (var receipt in receipts)
            {
                if (receipt == null) throw new ArgumentException("Missing receipt.", nameof(receipts));
                var row = new Row(receipt, referencePricePerLitre);
                rows.Add(row);
                total += row.Difference;
            }
            return new FuelPriceVariance(rows, total);
        }
    }
}
