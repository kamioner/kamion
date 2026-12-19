using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingShoePairs
    {
        public readonly struct Balance
        {
            public readonly string SizeId;
            public readonly long Pairs, MissingPairs, LeftRemaining, RightRemaining;

            internal Balance(string sizeId, long ordered, long left, long right)
            {
                SizeId = sizeId;
                Pairs = Math.Min(ordered, Math.Min(left, right));
                MissingPairs = ordered - Pairs;
                LeftRemaining = left - Pairs;
                RightRemaining = right - Pairs;
            }
        }

        // One definition per size in each list. Omitted sizes have zero demand or stock.
        public static (CargoFit.Verdict Status, IReadOnlyList<Balance> Results) Check(
            CargoFit.Feature? declared,
            IReadOnlyList<(string SizeId, long Pairs)> orders,
            IReadOnlyList<(string SizeId, long Left, long Right)> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (orders == null) throw new ArgumentNullException(nameof(orders));
            if (stock == null) throw new ArgumentNullException(nameof(stock));

            var demand = new Dictionary<string, long>(StringComparer.Ordinal);
            var supply = new Dictionary<string, (long Left, long Right)>(StringComparer.Ordinal);
            var sizes = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var order in orders)
            {
                ValidateId(order.SizeId, nameof(orders));
                if (order.Pairs < 0) throw new ArgumentOutOfRangeException(nameof(orders));
                demand.Add(order.SizeId, order.Pairs);
                sizes.Add(order.SizeId);
            }
            foreach (var item in stock)
            {
                ValidateId(item.SizeId, nameof(stock));
                if (item.Left < 0 || item.Right < 0)
                    throw new ArgumentOutOfRangeException(nameof(stock));
                supply.Add(item.SizeId, (item.Left, item.Right));
                sizes.Add(item.SizeId);
            }

            var results = new List<Balance>(sizes.Count);
            foreach (string id in sizes)
            {
                demand.TryGetValue(id, out long ordered);
                supply.TryGetValue(id, out var shoes);
                results.Add(new Balance(id, ordered, shoes.Left, shoes.Right));
            }
            return (fit.Status, results.AsReadOnly());
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Size ID is required.", parameter);
        }
    }
}
