using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Receipts of one company in ledger order. Time never determines attribution.</summary>
    public sealed class FuelAttributionTrace
    {
        public enum Category { A, B, OutsidePair }
        public enum Timing { BeforeEndA, AtEndA, Between, AtStartB, AfterStartB, AtBoth }

        public readonly struct Row
        {
            public FuelLedger.Receipt Receipt { get; }
            public Category Attribution { get; }
            public Timing Position { get; }

            internal Row(FuelLedger.Receipt receipt, Category attribution, Timing position)
            {
                Receipt = receipt;
                Attribution = attribution;
                Position = position;
            }
        }

        public IReadOnlyList<Row> Rows { get; }
        public decimal CostA { get; }
        public decimal CostB { get; }
        public decimal CostOutsidePair { get; }

        // Null means the caller supplied no odometer stream.
        public double? EmptyKm { get; }
        public double? AssignedKm { get; }
        public double? UnresolvedKm { get; }
        public decimal TotalCost => CostA + CostB + CostOutsidePair;
        public decimal LedgerCost { get; }
        public decimal CostDifference => TotalCost - LedgerCost;

        public FuelAttributionTrace(FuelLedger.Snapshot snapshot, Guid deliveryA, Guid deliveryB,
            long endASeconds, long startBSeconds, EmptyMileage mileage = null)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (deliveryA == Guid.Empty) throw new ArgumentException("Missing delivery A.", nameof(deliveryA));
            if (deliveryB == Guid.Empty || deliveryB == deliveryA)
                throw new ArgumentException("Expected a distinct delivery B.", nameof(deliveryB));
            if (endASeconds < 0) throw new ArgumentOutOfRangeException(nameof(endASeconds));
            if (startBSeconds < endASeconds) throw new ArgumentOutOfRangeException(nameof(startBSeconds));

            EmptyKm = mileage?.EmptyKm;
            AssignedKm = mileage?.LoadedKm;
            UnresolvedKm = mileage?.UnresolvedKm;
            LedgerCost = snapshot.TotalCost;

            var rows = new List<Row>(snapshot.Costs.Count);
            foreach (var receipt in snapshot.Costs)
            {
                Category category;
                if (receipt.DeliveryId == deliveryA)
                {
                    category = Category.A;
                    CostA += receipt.Cost;
                }
                else if (receipt.DeliveryId == deliveryB)
                {
                    category = Category.B;
                    CostB += receipt.Cost;
                }
                else
                {
                    category = Category.OutsidePair;
                    CostOutsidePair += receipt.Cost;
                }
                rows.Add(new Row(receipt, category, Locate(receipt.SimulationSeconds, endASeconds, startBSeconds)));
            }
            Rows = rows.AsReadOnly();
        }

        static Timing Locate(long seconds, long endA, long startB)
        {
            if (seconds < endA) return Timing.BeforeEndA;
            if (seconds == endA) return endA == startB ? Timing.AtBoth : Timing.AtEndA;
            if (seconds < startB) return Timing.Between;
            return seconds == startB ? Timing.AtStartB : Timing.AfterStartB;
        }
    }
}
