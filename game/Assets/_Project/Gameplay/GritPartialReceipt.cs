using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritPartialReceipt
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoAllocation, Allocated }

        public readonly struct Order
        {
            public readonly string Id, DepotId, FractionId;
            public readonly long DueMinute, OrderedKg, DeliveredKg;
            public readonly bool IsOpen;

            public Order(string id, string depotId, string fractionId, long dueMinute,
                long orderedKg, long deliveredKg, bool isOpen)
            {
                Id = id;
                DepotId = depotId;
                FractionId = fractionId;
                DueMinute = dueMinute;
                OrderedKg = orderedKg;
                DeliveredKg = deliveredKg;
                IsOpen = isOpen;
            }
        }

        public readonly struct Allocation
        {
            public readonly string OrderId;
            public readonly long AssignedKg, RemainingKg;
            public bool ClosesOrder => RemainingKg == 0;

            internal Allocation(Order order, long assignedKg)
            {
                OrderId = order.Id;
                AssignedKg = assignedKg;
                RemainingKg = checked(order.OrderedKg - order.DeliveredKg - assignedKg);
            }
        }

        // Surplus is defined only for a valid, compatible receipt.
        public static (Outcome Status, IReadOnlyList<Allocation> Allocations, long? SurplusKg)
            Allocate(CargoFit.Feature? declared, string depotId, string fractionId,
                long acceptedKg, IReadOnlyList<Order> orders)
        {
            var empty = Array.Empty<Allocation>();
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, empty, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, empty, null);

            if (orders == null || acceptedKg < 0 || string.IsNullOrWhiteSpace(depotId)
                || string.IsNullOrWhiteSpace(fractionId))
                return (Outcome.InvalidInput, empty, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<Order>();
            foreach (var order in orders)
            {
                if (string.IsNullOrWhiteSpace(order.Id) || !ids.Add(order.Id)
                    || string.IsNullOrWhiteSpace(order.DepotId)
                    || string.IsNullOrWhiteSpace(order.FractionId)
                    || order.DueMinute < 0 || order.OrderedKg < 0
                    || order.DeliveredKg < 0 || order.DeliveredKg > order.OrderedKg)
                    return (Outcome.InvalidInput, empty, null);

                if (order.IsOpen && order.DepotId == depotId && order.FractionId == fractionId
                    && order.DeliveredKg < order.OrderedKg)
                    candidates.Add(order);
            }

            candidates.Sort((a, b) =>
            {
                int byDeadline = a.DueMinute.CompareTo(b.DueMinute);
                return byDeadline != 0 ? byDeadline : string.CompareOrdinal(a.Id, b.Id);
            });

            // Subtract from the receipt directly. Total demand may exceed Int64.
            var allocations = new List<Allocation>();
            long surplus = acceptedKg;
            foreach (var order in candidates)
            {
                if (surplus == 0) break;
                long assigned = Math.Min(surplus, checked(order.OrderedKg - order.DeliveredKg));
                allocations.Add(new Allocation(order, assigned));
                surplus = checked(surplus - assigned);
            }
            return allocations.Count == 0
                ? (Outcome.NoAllocation, empty, acceptedKg)
                : (Outcome.Allocated, allocations.AsReadOnly(), surplus);
        }
    }
}
