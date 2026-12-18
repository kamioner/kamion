using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingCrates
    {
        public readonly struct Demand
        {
            public readonly string SizeId;
            public readonly int Pairs;

            public Demand(string sizeId, int pairs)
            {
                SizeId = sizeId;
                Pairs = pairs;
            }
        }

        public readonly struct Plan
        {
            public readonly long RequiredCrates;
            public readonly long EmptySlots;
            public readonly long Shortage;

            internal Plan(long requiredCrates, long emptySlots, long stock)
            {
                RequiredCrates = requiredCrates;
                EmptySlots = emptySlots;
                Shortage = Math.Max(0L, requiredCrates - stock);
            }
        }

        // Check the vehicle first. For compatible vehicles, invalid data throws
        // ArgumentException; insufficient stock still yields the complete plan.
        public static (CargoFit.Verdict Status, Plan? Result) Pack(
            IReadOnlyList<Demand> bySize, int pairsPerCrate, long stock, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (bySize == null) throw new ArgumentNullException(nameof(bySize));
            if (pairsPerCrate <= 0) throw new ArgumentOutOfRangeException(nameof(pairsPerCrate));
            if (stock < 0) throw new ArgumentOutOfRangeException(nameof(stock));

            var sizes = new HashSet<string>(StringComparer.Ordinal);
            // Each total is bounded by int.MaxValue entries times int.MaxValue.
            long crates = 0;
            long empty = 0;
            for (int i = 0; i < bySize.Count; i++)
            {
                Demand demand = bySize[i];
                if (string.IsNullOrWhiteSpace(demand.SizeId) || !sizes.Add(demand.SizeId))
                    throw new ArgumentException("Expected a unique, nonblank size ID.", nameof(bySize));
                if (demand.Pairs < 0)
                    throw new ArgumentOutOfRangeException(nameof(bySize), "Negative pair count.");

                crates += demand.Pairs / pairsPerCrate;
                int remainder = demand.Pairs % pairsPerCrate;
                if (remainder != 0)
                {
                    crates++;
                    empty += pairsPerCrate - remainder;
                }
            }

            return (fit.Status, new Plan(crates, empty, stock));
        }
    }
}
