using System;
using System.Collections.Generic;
using System.Numerics;

namespace Game.Gameplay
{
    public static class NewsprintQuota
    {
        public enum Status { Unknown, Incompatible, InvalidData, Allocated }

        public readonly struct Order
        {
            public readonly string Id;
            public readonly string PointId;
            public readonly int Copies;

            public Order(string id, string pointId, int copies)
            {
                Id = id;
                PointId = pointId;
                Copies = copies;
            }
        }

        public sealed class Result
        {
            public Status Decision { get; }
            public IReadOnlyDictionary<string, int> ByPoint { get; }

            internal Result(Status decision, SortedDictionary<string, int> allocation = null)
            {
                Decision = decision;
                ByPoint = allocation ?? new SortedDictionary<string, int>(StringComparer.Ordinal);
            }
        }

        // Each order is a separate event. Round once per point, including zero orders.
        public static Result Allocate(CargoFit.Feature? declared, int stock, IReadOnlyList<Order> orders)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (stock < 0 || orders == null) return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var demand = new Dictionary<string, long>(StringComparer.Ordinal);
            // Count and Copies are both bounded by Int32.MaxValue, so their product fits Int64.
            long total = 0;
            for (int i = 0; i < orders.Count; i++)
            {
                Order order = orders[i];
                if (string.IsNullOrWhiteSpace(order.Id) || string.IsNullOrWhiteSpace(order.PointId)
                    || order.Copies < 0 || !ids.Add(order.Id))
                    return new Result(Status.InvalidData);

                demand.TryGetValue(order.PointId, out long previous);
                demand[order.PointId] = previous + order.Copies;
                total += order.Copies;
            }

            var allocation = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var ranking = new List<(string PointId, long Remainder)>();
            int target = (int)Math.Min(stock, total);
            int remaining = target;
            foreach (var point in demand)
            {
                int copies = 0;
                if (target > 0)
                {
                    // Aggregated point demand times stock can exceed Int64.
                    copies = (int)BigInteger.DivRem((BigInteger)target * point.Value, total, out var remainder);
                    if (remainder > 0) ranking.Add((point.Key, (long)remainder));
                }
                allocation.Add(point.Key, copies);
                remaining -= copies;
            }

            if (remaining > 0)
            {
                ranking.Sort((a, b) =>
                {
                    int byRemainder = b.Remainder.CompareTo(a.Remainder);
                    return byRemainder != 0 ? byRemainder : string.CompareOrdinal(a.PointId, b.PointId);
                });
                for (int i = 0; i < remaining; i++)
                    allocation[ranking[i].PointId]++;
            }
            return new Result(Status.Allocated, allocation);
        }
    }
}
