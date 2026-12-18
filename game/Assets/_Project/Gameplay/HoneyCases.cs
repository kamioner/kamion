using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyCases
    {
        public readonly struct Sku
        {
            public readonly string Id;
            public readonly long Jars;
            public readonly long JarsPerCase;

            public Sku(string id, long jars, long jarsPerCase)
            {
                Id = id;
                Jars = jars;
                JarsPerCase = jarsPerCase;
            }
        }

        public readonly struct Allocation
        {
            public readonly string Id;
            public readonly long PackedCases;
            public readonly long WaitingCases;
            // Only jars left after setting aside all full groups, including those waiting.
            public readonly long LooseJars;

            internal Allocation(Sku sku, long available)
            {
                Id = sku.Id;
                long full = sku.Jars / sku.JarsPerCase;
                PackedCases = Math.Min(available, full);
                WaitingCases = full - PackedCases;
                LooseJars = sku.Jars % sku.JarsPerCase;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Allocation> Rows { get; }
            public long UnusedCases { get; }
            public long WaitingCases { get; }
            public long LooseJars { get; }

            internal Plan(IEnumerable<Sku> ordered, long stock)
            {
                var rows = new List<Allocation>();
                foreach (var sku in ordered)
                {
                    var row = new Allocation(sku, stock);
                    rows.Add(row);
                    stock -= row.PackedCases;
                    WaitingCases = checked(WaitingCases + row.WaitingCases);
                    LooseJars = checked(LooseJars + row.LooseJars);
                }
                Rows = rows.AsReadOnly();
                UnusedCases = stock;
            }
        }

        // One stock snapshot per SKU. Shortages produce a plan, invalid data throws.
        public static (CargoFit.Verdict Status, Plan Packing) Pack(
            CargoFit.Feature? declared, IEnumerable<Sku> skus, long stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (skus == null) throw new ArgumentNullException(nameof(skus));
            if (stock < 0) throw new ArgumentOutOfRangeException(nameof(stock));

            var ordered = new SortedDictionary<string, Sku>(StringComparer.Ordinal);
            foreach (var sku in skus)
            {
                if (string.IsNullOrWhiteSpace(sku.Id))
                    throw new ArgumentException("Missing SKU ID.", nameof(skus));
                if (sku.Jars < 0 || sku.JarsPerCase <= 0)
                    throw new ArgumentOutOfRangeException(nameof(skus), sku.Id, "Invalid jar count or case size.");
                ordered.Add(sku.Id, sku);
            }
            return (fit.Status, new Plan(ordered.Values, stock));
        }
    }
}
