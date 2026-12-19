using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayLoanSplit
    {
        public readonly struct Order
        {
            public readonly string BranchId;
            public readonly int Requested;

            public Order(string branchId, int requested)
            {
                BranchId = branchId;
                Requested = requested;
            }
        }

        public readonly struct Allocation
        {
            public readonly string BranchId;
            public readonly int Assigned;
            public readonly int Missing;

            internal Allocation(Order order, int assigned)
            {
                BranchId = order.BranchId;
                Assigned = assigned;
                Missing = order.Requested - assigned;
            }
        }

        // One title per call. Invalid orders throw even when transport is unavailable.
        public static (CargoFit.Verdict Status, IReadOnlyList<Allocation> Allocations) Split(
            int available, IEnumerable<Order> orders, CargoFit.Feature? declared)
        {
            if (available < 0) throw new ArgumentOutOfRangeException(nameof(available));
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var sorted = new List<Order>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var order in orders)
            {
                string id = order.BranchId;
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                    throw new ArgumentException("Expected unique, nonempty, trimmed branch IDs.", nameof(orders));
                if (order.Requested < 0)
                    throw new ArgumentOutOfRangeException(nameof(orders), "Negative demand.");
                sorted.Add(order);
            }

            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            sorted.Sort((a, b) => string.CompareOrdinal(a.BranchId, b.BranchId));

            // Find the largest affordable number of full rounds. Count * int.MaxValue fits in long.
            int rounds = 0;
            int upper = available;
            while (rounds < upper)
            {
                int mid = rounds + (int)(((long)upper - rounds + 1) / 2);
                long cost = 0;
                foreach (var order in sorted) cost += Math.Min(order.Requested, mid);
                if (cost <= available) rounds = mid;
                else upper = mid - 1;
            }

            int remaining = available;
            foreach (var order in sorted) remaining -= Math.Min(order.Requested, rounds);

            var result = new List<Allocation>(sorted.Count);
            foreach (var order in sorted)
            {
                int assigned = Math.Min(order.Requested, rounds);
                if (remaining > 0 && assigned < order.Requested)
                {
                    assigned++;
                    remaining--;
                }
                result.Add(new Allocation(order, assigned));
            }
            return (status, result.AsReadOnly());
        }
    }
}
