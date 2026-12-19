using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotSplit
    {
        public readonly struct Order
        {
            public readonly string StoreId;
            public readonly int Cartons;

            public Order(string storeId, int cartons)
            {
                StoreId = storeId;
                Cartons = cartons;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Order> Allocations { get; }
            public int FreeStock { get; }

            internal Result(Order[] allocations, int freeStock)
            {
                Allocations = Array.AsReadOnly(allocations);
                FreeStock = freeStock;
            }
        }

        // One edition per call. Check the vehicle before validating store definitions.
        public static (CargoFit.Verdict Status, Result Split) Allocate(
            int stock, IReadOnlyList<Order> orders, CargoFit.Feature? declared)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (stock < 0) throw new ArgumentOutOfRangeException(nameof(stock));
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var allocations = new Order[orders.Count];
            long demand = 0;
            for (int i = 0; i < allocations.Length; i++)
            {
                var order = orders[i];
                if (string.IsNullOrWhiteSpace(order.StoreId) || !ids.Add(order.StoreId))
                    throw new ArgumentException("Expected a distinct nonblank store ID.", nameof(orders));
                if (order.Cartons < 0) throw new ArgumentOutOfRangeException(nameof(orders));
                demand += order.Cartons;
                allocations[i] = order;
            }

            if (stock >= demand)
                return (status, new Result(allocations, stock - (int)demand));

            // Both the total and each numerator are bounded by int.MaxValue squared.
            var ranks = new List<(long Remainder, int Index)>();
            int remaining = stock;
            for (int i = 0; i < allocations.Length; i++)
            {
                var order = allocations[i];
                long numerator = (long)stock * order.Cartons;
                int whole = (int)(numerator / demand);
                allocations[i] = new Order(order.StoreId, whole);
                remaining -= whole;
                long remainder = numerator % demand;
                if (remainder > 0) ranks.Add((remainder, i));
            }

            ranks.Sort((a, b) =>
            {
                int byRemainder = b.Remainder.CompareTo(a.Remainder);
                return byRemainder != 0 ? byRemainder :
                    string.CompareOrdinal(allocations[a.Index].StoreId, allocations[b.Index].StoreId);
            });

            // Only positive fractions can gain a carton. Keep the original store order.
            for (int i = 0; i < remaining; i++)
            {
                int index = ranks[i].Index;
                var share = allocations[index];
                allocations[index] = new Order(share.StoreId, share.Cartons + 1);
            }
            return (status, new Result(allocations, 0));
        }
    }
}
