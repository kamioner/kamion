using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileShade
    {
        public readonly struct Line
        {
            public readonly string ShapeId;
            public readonly int Pieces;

            public Line(string shapeId, int pieces)
            {
                ShapeId = shapeId;
                Pieces = pieces;
            }
        }

        public readonly struct Firing
        {
            public readonly string Id;
            public readonly IReadOnlyList<Line> Stock;

            public Firing(string id, IReadOnlyList<Line> stock)
            {
                Id = id;
                Stock = stock;
            }
        }

        public readonly struct Choice
        {
            public readonly string FiringId;
            public readonly long Surplus;

            internal Choice(string firingId, long surplus)
            {
                FiringId = firingId;
                Surplus = surplus;
            }
        }

        // Compatible + null means no single firing covers the order.
        // Invalid definitions throw ArgumentException, including in later firings.
        public static (CargoFit.Verdict Status, Choice? Selection) Select(
            CargoFit.Feature? declared, IReadOnlyList<Line> order, IReadOnlyList<Firing> firings)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (order == null || order.Count == 0) throw new ArgumentException("Empty order.", nameof(order));
            if (firings == null) throw new ArgumentNullException(nameof(firings));

            var demand = Index(order, 1);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Choice? best = null;
            foreach (var firing in firings)
            {
                if (string.IsNullOrWhiteSpace(firing.Id) || !ids.Add(firing.Id) || firing.Stock == null)
                    throw new ArgumentException("Invalid or duplicate firing.", nameof(firings));

                var stock = Index(firing.Stock, 0);
                long surplus = 0;
                bool sufficient = true;
                foreach (var item in demand)
                {
                    if (!stock.TryGetValue(item.Key, out int pieces) || pieces < item.Value)
                    {
                        sufficient = false;
                        break;
                    }
                    // At most Int32.MaxValue lines of Int32 quantities fit in Int64.
                    surplus = checked(surplus + (pieces - item.Value));
                }

                if (sufficient && (!best.HasValue || surplus < best.Value.Surplus ||
                    (surplus == best.Value.Surplus && string.CompareOrdinal(firing.Id, best.Value.FiringId) < 0)))
                    best = new Choice(firing.Id, surplus);
            }
            return (status, best);
        }

        private static Dictionary<string, int> Index(IReadOnlyList<Line> lines, int minimum)
        {
            var result = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.ShapeId) || line.Pieces < minimum ||
                    result.ContainsKey(line.ShapeId))
                    throw new ArgumentException("Invalid or duplicate shape.", nameof(lines));
                result.Add(line.ShapeId, line.Pieces);
            }
            return result;
        }
    }
}
