using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SeedlingOrder
    {
        public readonly struct Order
        {
            public readonly string Id, DistrictId, SpeciesId, OriginId;
            public readonly long PlantingMinute, Quantity;

            public Order(string id, string districtId, string speciesId, string originId,
                long plantingMinute, long quantity)
            {
                Id = id;
                DistrictId = districtId;
                SpeciesId = speciesId;
                OriginId = originId;
                PlantingMinute = plantingMinute;
                Quantity = quantity;
            }
        }

        // One nursery balance per species and origin, shared by all districts.
        public readonly struct Stock
        {
            public readonly string SpeciesId, OriginId;
            public readonly long Quantity;

            public Stock(string speciesId, string originId, long quantity)
            {
                SpeciesId = speciesId;
                OriginId = originId;
                Quantity = quantity;
            }
        }

        public sealed class Demand
        {
            public readonly string DistrictId, SpeciesId, OriginId;
            public long Requested { get; private set; }
            public long Allocated { get; private set; }
            public long Shortage => Requested - Allocated;

            internal Demand(Order order)
            {
                DistrictId = order.DistrictId;
                SpeciesId = order.SpeciesId;
                OriginId = order.OriginId;
            }

            internal void Add(long requested, long allocated)
            {
                Requested = checked(Requested + requested);
                Allocated = checked(Allocated + allocated);
            }
        }

        public sealed class Plan
        {
            public readonly IReadOnlyList<(Order Order, long Allocated, long Shortage)> Allocations;
            // Groups follow their first occurrence in allocation order.
            public readonly IReadOnlyList<Demand> Totals;

            internal Plan(List<(Order, long, long)> allocations, List<Demand> totals)
            {
                Allocations = allocations.AsReadOnly();
                Totals = totals.AsReadOnly();
            }
        }

        // Invalid definitions throw. Insufficient stock produces a partial plan.
        public static (CargoFit.Verdict Status, Plan Result) Allocate(CargoFit.Feature? declared,
            IReadOnlyList<Order> orders, IReadOnlyList<Stock> stock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (orders == null) throw new ArgumentNullException(nameof(orders));
            if (stock == null) throw new ArgumentNullException(nameof(stock));

            var remaining = new Dictionary<(string, string), long>();
            foreach (var item in stock)
            {
                RequireId(item.SpeciesId, nameof(item.SpeciesId));
                RequireId(item.OriginId, nameof(item.OriginId));
                if (item.Quantity < 0) throw new ArgumentOutOfRangeException(nameof(stock));
                remaining.Add((item.SpeciesId, item.OriginId), item.Quantity);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var queue = new List<Order>(orders.Count);
            foreach (var order in orders)
            {
                RequireId(order.Id, nameof(order.Id));
                RequireId(order.DistrictId, nameof(order.DistrictId));
                RequireId(order.SpeciesId, nameof(order.SpeciesId));
                RequireId(order.OriginId, nameof(order.OriginId));
                if (!ids.Add(order.Id)) throw new ArgumentException("Duplicate order ID.", nameof(orders));
                if (order.Quantity <= 0 || order.PlantingMinute < 0)
                    throw new ArgumentOutOfRangeException(nameof(orders));
                queue.Add(order);
            }
            queue.Sort((a, b) =>
            {
                int time = a.PlantingMinute.CompareTo(b.PlantingMinute);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            var groups = new Dictionary<(string, string, string), Demand>();
            var totals = new List<Demand>();
            var allocations = new List<(Order, long, long)>(queue.Count);
            foreach (var order in queue)
            {
                var key = (order.SpeciesId, order.OriginId);
                remaining.TryGetValue(key, out long available);
                long allocated = Math.Min(available, order.Quantity);
                remaining[key] = available - allocated;
                allocations.Add((order, allocated, order.Quantity - allocated));

                var group = (order.DistrictId, order.SpeciesId, order.OriginId);
                if (!groups.TryGetValue(group, out var demand))
                {
                    demand = new Demand(order);
                    groups.Add(group, demand);
                    totals.Add(demand);
                }
                demand.Add(order.Quantity, allocated);
            }
            return (fit.Status, new Plan(allocations, totals));
        }

        private static void RequireId(string id, string field)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing ID.", field);
        }
    }
}
