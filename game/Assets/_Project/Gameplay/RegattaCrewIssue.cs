using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaCrewIssue
    {
        public readonly struct Order
        {
            public readonly string ClubId;
            public readonly IReadOnlyDictionary<string, int> Sizes;

            public Order(string clubId, IReadOnlyDictionary<string, int> sizes)
            {
                ClubId = clubId;
                Sizes = sizes;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Order> Issued { get; }
            public IReadOnlyList<string> Refused { get; }
            public IReadOnlyDictionary<string, int> Remaining { get; }

            internal Result(List<Order> issued, List<string> refused, SortedDictionary<string, int> remaining)
            {
                Issued = issued;
                Refused = refused;
                Remaining = remaining;
            }
        }

        // Stock defines the size catalogue, including sizes with zero availability.
        public static (CargoFit.Verdict Status, Result Outcome) Issue(
            CargoFit.Feature? declared, IReadOnlyDictionary<string, int> stock, IReadOnlyList<Order> queue)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (queue == null) throw new ArgumentNullException(nameof(queue));

            var remaining = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.Key) || item.Value < 0)
                    throw new ArgumentException("Invalid stock entry.", nameof(stock));
                remaining.Add(item.Key, item.Value);
            }

            var clubs = new HashSet<string>(StringComparer.Ordinal);
            var issued = new List<Order>();
            var refused = new List<string>();
            foreach (var order in queue)
            {
                if (string.IsNullOrWhiteSpace(order.ClubId) || !clubs.Add(order.ClubId))
                    throw new ArgumentException("Missing or repeated club ID.", nameof(queue));
                if (order.Sizes == null || order.Sizes.Count == 0)
                    throw new ArgumentException("Empty order.", nameof(queue));

                var sizes = new SortedDictionary<string, int>(StringComparer.Ordinal);
                bool complete = true;
                foreach (var item in order.Sizes)
                {
                    if (string.IsNullOrWhiteSpace(item.Key) || item.Value <= 0 ||
                        !remaining.TryGetValue(item.Key, out int available))
                        throw new ArgumentException("Invalid quantity or unknown size.", nameof(queue));
                    sizes.Add(item.Key, item.Value);
                    if (item.Value > available) complete = false;
                }

                if (!complete)
                {
                    refused.Add(order.ClubId);
                    continue;
                }

                foreach (var item in sizes)
                    remaining[item.Key] = checked(remaining[item.Key] - item.Value);
                issued.Add(new Order(order.ClubId, sizes));
            }

            return (fit.Status, new Result(issued, refused, remaining));
        }
    }
}
