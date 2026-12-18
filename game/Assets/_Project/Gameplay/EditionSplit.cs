using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class EditionSplit
    {
        public readonly struct Order
        {
            public readonly string Id;
            public readonly int Cartons;

            public Order(string id, int cartons)
            {
                Id = id;
                Cartons = cartons;
            }
        }

        public readonly struct Allocation
        {
            public readonly string Id;
            public readonly int Assigned;
            public readonly int Unfulfilled;

            internal Allocation(Order order, int assigned)
            {
                Id = order.Id;
                Assigned = assigned;
                Unfulfilled = order.Cartons - assigned;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Allocation> Allocations { get; }
            public int FreeStock { get; }

            internal Result(Allocation[] allocations, int freeStock)
            {
                Allocations = Array.AsReadOnly(allocations);
                FreeStock = freeStock;
            }
        }

        public static (CargoFit.Verdict Status, Result Split) Allocate(
            int stock, IReadOnlyList<Order> orders, CargoFit.Feature? declared)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stock < 0) throw new ArgumentOutOfRangeException(nameof(stock));
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long demand = 0;
            foreach (var order in orders)
            {
                if (string.IsNullOrWhiteSpace(order.Id) || order.Id != order.Id.Trim() || !ids.Add(order.Id))
                    throw new ArgumentException("Expected unique, nonblank, trimmed shop IDs.", nameof(orders));
                if (order.Cartons < 0) throw new ArgumentOutOfRangeException(nameof(orders));
                demand = checked(demand + order.Cartons);
            }

            var allocations = new Allocation[orders.Count];
            int available = (int)Math.Min(stock, demand);
            int remaining = available;
            var ranking = new List<(int Index, long Remainder)>();
            for (int i = 0; i < orders.Count; i++)
            {
                var order = orders[i];
                // Both factors are nonnegative Int32 values, so their product fits in Int64.
                long numerator = (long)available * order.Cartons;
                int assigned = demand == 0 ? 0 : (int)(numerator / demand);
                allocations[i] = new Allocation(order, assigned);
                remaining -= assigned;
                if (demand > 0 && numerator % demand != 0)
                    ranking.Add((i, numerator % demand));
            }

            ranking.Sort((a, b) =>
            {
                int byRemainder = b.Remainder.CompareTo(a.Remainder);
                return byRemainder != 0 ? byRemainder :
                    string.CompareOrdinal(orders[a.Index].Id, orders[b.Index].Id);
            });

            // Only non-integral quotas can gain a carton without exceeding the order.
            for (int k = 0; k < remaining; k++)
            {
                int i = ranking[k].Index;
                allocations[i] = new Allocation(orders[i], allocations[i].Assigned + 1);
            }
            return (status, new Result(allocations, stock - available));
        }
    }
}
