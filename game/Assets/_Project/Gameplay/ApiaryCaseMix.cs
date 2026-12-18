using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryCaseMix
    {
        public readonly struct Stock
        {
            public readonly string Sku;
            public readonly long Jars;

            public Stock(string sku, long jars) => (Sku, Jars) = (sku, jars);
        }

        public readonly struct Line
        {
            public readonly string Sku;
            public readonly long Cases;
            public readonly long JarsPerCase;

            public Line(string sku, long cases, long jarsPerCase) =>
                (Sku, Cases, JarsPerCase) = (sku, cases, jarsPerCase);
        }

        public readonly struct Order
        {
            public readonly string Id;
            public readonly IReadOnlyList<Line> Lines;

            public Order(string id, params Line[] lines) => (Id, Lines) = (id, lines);
        }

        public enum Status { Unknown, Incompatible, InvalidData, Compatible }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<string> Packed { get; }
            public IReadOnlyList<string> Skipped { get; }
            public IReadOnlyDictionary<string, long> Remaining { get; }

            internal Result(Status state, List<string> packed = null, List<string> skipped = null,
                SortedDictionary<string, long> remaining = null)
            {
                State = state;
                Packed = packed?.ToArray() ?? Array.Empty<string>();
                Skipped = skipped?.ToArray() ?? Array.Empty<string>();
                Remaining = remaining ?? new SortedDictionary<string, long>(StringComparer.Ordinal);
            }
        }

        // Missing stock means zero jars. Invalid data discards the entire plan.
        public static Result Pack(CargoFit.Feature? declared, IReadOnlyList<Stock> stock,
            IReadOnlyList<Order> orders)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (stock == null || orders == null) return new Result(Status.InvalidData);

            var remaining = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.Sku) || item.Jars < 0 || remaining.ContainsKey(item.Sku))
                    return new Result(Status.InvalidData);
                remaining.Add(item.Sku, item.Jars);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var packed = new List<string>();
            var skipped = new List<string>();
            foreach (var order in orders)
            {
                if (string.IsNullOrWhiteSpace(order.Id) || !ids.Add(order.Id) ||
                    order.Lines == null || order.Lines.Count == 0)
                    return new Result(Status.InvalidData);

                var needed = new Dictionary<string, long>(StringComparer.Ordinal);
                foreach (var line in order.Lines)
                {
                    if (string.IsNullOrWhiteSpace(line.Sku) || line.Cases <= 0 || line.JarsPerCase <= 0)
                        return new Result(Status.InvalidData);

                    needed.TryGetValue(line.Sku, out long total);
                    if (line.Cases > (long.MaxValue - total) / line.JarsPerCase)
                        return new Result(Status.InvalidData);
                    needed[line.Sku] = total + line.Cases * line.JarsPerCase;
                }

                if (!CanPack(remaining, needed))
                {
                    skipped.Add(order.Id);
                    continue;
                }

                foreach (var pair in needed)
                    remaining[pair.Key] -= pair.Value;
                packed.Add(order.Id);
            }
            return new Result(Status.Compatible, packed, skipped, remaining);
        }

        private static bool CanPack(IReadOnlyDictionary<string, long> remaining,
            Dictionary<string, long> needed)
        {
            foreach (var pair in needed)
                if (!remaining.TryGetValue(pair.Key, out long jars) || jars < pair.Value)
                    return false;
            return true;
        }
    }
}
