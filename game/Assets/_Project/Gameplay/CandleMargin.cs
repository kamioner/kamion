using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleMargin
    {
        // Returns and losses are trip totals for this variant across all pallets.
        public readonly struct Variant
        {
            public readonly string Id;
            public readonly long BuyGr, SellGr, Returned, Lost;

            public Variant(string id, long buyGr, long sellGr, long returned, long lost)
            {
                Id = id;
                BuyGr = buyGr;
                SellGr = sellGr;
                Returned = returned;
                Lost = lost;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string Id, long Sold, long RevenueGr, long PurchaseGr)> Lines { get; }
            public long RevenueGr { get; }
            public long PurchaseGr { get; }
            public long FeesGr { get; }
            public long FuelGr { get; }
            public long NetGr { get; }

            internal Result(List<(string, long, long, long)> lines, long revenue, long purchase,
                long fees, long fuel)
            {
                Lines = lines.AsReadOnly();
                RevenueGr = revenue;
                PurchaseGr = purchase;
                FeesGr = fees;
                FuelGr = fuel;
                NetGr = checked(revenue - purchase - fees - fuel);
            }
        }

        // Each pallet contains one variant. Only Compatible validates trip data.
        // Invalid data throws ArgumentException, unrepresentable totals throw OverflowException.
        public static (CargoFit.Verdict Status, Result Margin) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Variant> variants,
            IReadOnlyList<(string Id, string VariantId, long Issued)> pallets,
            long feesGr, long fuelMl, int fuelGrPerLitre)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (variants == null || variants.Count == 0 || pallets == null || pallets.Count == 0)
                throw new ArgumentException("Expected variants and loaded pallets.");
            if (feesGr < 0 || fuelMl < 0 || fuelGrPerLitre < 0)
                throw new ArgumentException("Negative trip cost, fuel volume or price.");

            var issued = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var v in variants)
            {
                if (string.IsNullOrWhiteSpace(v.Id) || v.BuyGr < 0 || v.SellGr < 0 ||
                    v.Returned < 0 || v.Lost < 0)
                    throw new ArgumentException("Invalid variant.", nameof(variants));
                issued.Add(v.Id, 0);
            }

            checked
            {
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var p in pallets)
                {
                    if (string.IsNullOrWhiteSpace(p.Id) || !ids.Add(p.Id) || p.Issued <= 0 ||
                        string.IsNullOrWhiteSpace(p.VariantId) || !issued.ContainsKey(p.VariantId))
                        throw new ArgumentException("Invalid pallet or variant reference.", nameof(pallets));
                    issued[p.VariantId] += p.Issued;
                }

                var lines = new List<(string Id, long Sold, long RevenueGr, long PurchaseGr)>();
                long revenue = 0, purchase = 0;
                foreach (var v in variants)
                {
                    long charged = issued[v.Id] - v.Returned;
                    if (charged < v.Lost)
                        throw new ArgumentException("Returns and losses exceed issued quantity.", nameof(variants));
                    long sold = charged - v.Lost;
                    long sales = sold * v.SellGr;
                    long cost = charged * v.BuyGr;
                    lines.Add((v.Id, sold, sales, cost));
                    revenue += sales;
                    purchase += cost;
                }
                lines.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
                long fuel = (long)decimal.Round((decimal)fuelMl * fuelGrPerLitre / 1000m,
                    0, MidpointRounding.AwayFromZero);
                return (fit.Status, new Result(lines, revenue, purchase, feesGr, fuel));
            }
        }
    }
}
