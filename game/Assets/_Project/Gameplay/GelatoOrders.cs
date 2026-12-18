using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoOrders
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Success }

        public readonly struct Order
        {
            public readonly string Id, PointId, FlavorId;
            public readonly long FromMinute, ToMinute, Cartons;

            public Order(string id, string pointId, string flavorId, long fromMinute,
                long toMinute, long cartons)
            {
                Id = id;
                PointId = pointId;
                FlavorId = flavorId;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                Cartons = cartons;
            }

            internal (string, string, long, long) Key => (PointId, FlavorId, FromMinute, ToMinute);
        }

        // Each group keeps its ordinal-first order ID. Windows must match exactly.
        public static (Status Status, IReadOnlyList<Order> Groups) Merge(
            IReadOnlyList<Order> orders, long capacityCartons, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, Array.Empty<Order>());
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, Array.Empty<Order>());

            var invalid = (Status.InvalidData, Array.Empty<Order>());
            if (orders == null || orders.Count == 0 || capacityCartons <= 0) return invalid;

            var unique = new SortedDictionary<string, Order>(StringComparer.Ordinal);
            long total = 0;
            foreach (var order in orders)
            {
                if (string.IsNullOrWhiteSpace(order.Id) || string.IsNullOrWhiteSpace(order.PointId) ||
                    string.IsNullOrWhiteSpace(order.FlavorId) || order.FromMinute < 0 ||
                    order.ToMinute <= order.FromMinute || order.Cartons <= 0)
                    return invalid;

                if (unique.TryGetValue(order.Id, out var previous))
                {
                    if (previous.Key != order.Key || previous.Cartons != order.Cartons) return invalid;
                    continue;
                }

                if (order.Cartons > long.MaxValue - total) return invalid;
                total += order.Cartons;
                unique.Add(order.Id, order);
            }

            if (total > capacityCartons) return (Status.Infeasible, Array.Empty<Order>());

            var indices = new Dictionary<(string, string, long, long), int>();
            var groups = new List<Order>();
            foreach (var order in unique.Values)
            {
                if (!indices.TryGetValue(order.Key, out int index))
                {
                    indices.Add(order.Key, groups.Count);
                    groups.Add(order);
                    continue;
                }

                // Positive subtotals are bounded by the validated trip total.
                var first = groups[index];
                groups[index] = new Order(first.Id, first.PointId, first.FlavorId,
                    first.FromMinute, first.ToMinute, first.Cartons + order.Cartons);
            }
            return (Status.Success, groups.AsReadOnly());
        }
    }
}
