using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Values accepted tiles in PLN grosze without issuing payment.</summary>
    public static class KilnTileBalance
    {
        public readonly struct Pieces
        {
            public readonly string TileId;
            public readonly long Count;

            public Pieces(string tileId, long count)
            {
                TileId = tileId;
                Count = count;
            }
        }

        public sealed class Order
        {
            public readonly string Id;
            public readonly long RequestedSets;
            public readonly long PriceGrosze;
            public readonly IReadOnlyList<Pieces> Recipe;
            public readonly IReadOnlyList<Pieces> Accepted;

            public Order(string id, long requestedSets, long priceGrosze,
                IReadOnlyList<Pieces> recipe, IReadOnlyList<Pieces> accepted)
            {
                Id = id;
                RequestedSets = requestedSets;
                PriceGrosze = priceGrosze;
                Recipe = recipe;
                Accepted = accepted;
            }
        }

        public sealed class Balance
        {
            public readonly string OrderId;
            public readonly long Sets;
            public readonly long ValueGrosze;
            public readonly IReadOnlyList<Pieces> Remaining;

            internal Balance(Order order, long sets, List<Pieces> remaining)
            {
                OrderId = order.Id;
                Sets = sets;
                ValueGrosze = checked(sets * order.PriceGrosze);
                Remaining = remaining.AsReadOnly();
            }
        }

        // Invalid definitions throw ArgumentException. A shortage is a valid partial or zero balance.
        public static (CargoFit.Verdict Status, IReadOnlyList<Balance> Results) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Order> orders)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<Balance>();
            foreach (var order in orders)
            {
                if (order == null || string.IsNullOrWhiteSpace(order.Id) || !ids.Add(order.Id))
                    throw new ArgumentException("Missing or duplicate order ID.", nameof(orders));
                if (order.RequestedSets <= 0 || order.PriceGrosze < 0)
                    throw new ArgumentOutOfRangeException(nameof(orders), order.Id);
                results.Add(Compute(order));
            }
            return (fit.Status, results.AsReadOnly());
        }

        private static Balance Compute(Order order)
        {
            if (order.Recipe == null || order.Recipe.Count == 0 || order.Accepted == null)
                throw new ArgumentException("Expected a nonempty recipe and an acceptance list.", nameof(order));

            var stock = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var part in order.Recipe)
            {
                if (string.IsNullOrWhiteSpace(part.TileId) || part.Count <= 0 || stock.ContainsKey(part.TileId))
                    throw new ArgumentException("Invalid or duplicate recipe component.", nameof(order));
                stock.Add(part.TileId, 0);
            }

            // Multiple receipts of the same tile are separate events.
            foreach (var receipt in order.Accepted)
            {
                if (string.IsNullOrWhiteSpace(receipt.TileId) || receipt.Count < 0 ||
                    !stock.TryGetValue(receipt.TileId, out long count))
                    throw new ArgumentException("Invalid receipt or unknown tile.", nameof(order));
                stock[receipt.TileId] = checked(count + receipt.Count);
            }

            long sets = order.RequestedSets;
            foreach (var part in order.Recipe)
                sets = Math.Min(sets, stock[part.TileId] / part.Count);
            foreach (var part in order.Recipe)
                stock[part.TileId] -= checked(sets * part.Count);

            var remaining = new List<Pieces>(stock.Count);
            foreach (var pair in stock)
                remaining.Add(new Pieces(pair.Key, pair.Value));
            return new Balance(order, sets, remaining);
        }
    }
}
