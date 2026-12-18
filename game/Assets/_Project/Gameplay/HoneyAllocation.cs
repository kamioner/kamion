using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyAllocation
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoAllocation, Allocated }

        public readonly struct Order
        {
            public readonly string Id;
            public readonly string StoreId;
            public readonly long DueMinute;
            public readonly long Cases;
            public readonly bool AllowSplit;

            public Order(string id, string storeId, long dueMinute, long cases, bool allowSplit)
            {
                Id = id;
                StoreId = storeId;
                DueMinute = dueMinute;
                Cases = cases;
                AllowSplit = allowSplit;
            }
        }

        public readonly struct Line
        {
            public readonly Order Order;
            public readonly long Allocated;
            public long Backlog => Order.Cases - Allocated;

            internal Line(Order order, long allocated)
            {
                Order = order;
                Allocated = allocated;
            }
        }

        public sealed class Result
        {
            public Status Status { get; }
            public IReadOnlyList<Line> Lines { get; }
            public long? RemainingCases { get; }

            internal Result(Status status, Line[] lines = null, long? remainingCases = null)
            {
                Status = status;
                Lines = Array.AsReadOnly(lines ?? Array.Empty<Line>());
                RemainingCases = remainingCases;
            }
        }

        // All orders refer to the single stock SKU. Only order IDs must be unique.
        public static Result Allocate(CargoFit.Feature? declared, string sku, long stockCases,
            IReadOnlyList<Order> orders)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (string.IsNullOrWhiteSpace(sku) || stockCases < 0 || orders == null)
                return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<Order>(orders.Count);
            foreach (var order in orders)
            {
                if (string.IsNullOrWhiteSpace(order.Id) || string.IsNullOrWhiteSpace(order.StoreId)
                    || order.DueMinute < 0 || order.Cases <= 0 || !ids.Add(order.Id))
                    return new Result(Status.InvalidData);
                sorted.Add(order);
            }

            sorted.Sort((a, b) =>
            {
                int byTime = a.DueMinute.CompareTo(b.DueMinute);
                return byTime != 0 ? byTime : string.CompareOrdinal(a.Id, b.Id);
            });

            // Never sum demand. Each subtraction is bounded by the current stock.
            long remaining = stockCases;
            var lines = new Line[sorted.Count];
            for (int i = 0; i < sorted.Count; i++)
            {
                var order = sorted[i];
                long allocated = order.AllowSplit || order.Cases <= remaining
                    ? Math.Min(order.Cases, remaining) : 0;
                lines[i] = new Line(order, allocated);
                remaining -= allocated;
            }

            return new Result(remaining == stockCases ? Status.NoAllocation : Status.Allocated,
                lines, remaining);
        }
    }
}
