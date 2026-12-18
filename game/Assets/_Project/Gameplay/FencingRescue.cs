using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingRescue
    {
        public enum Status { InvalidInput, NoSolution, Unknown, Incompatible, Selected }

        public readonly struct Warehouse
        {
            public readonly string Id;
            public readonly long DistanceMeters;
            public readonly long PickingMinutes;
            public readonly long TravelMinutes;
            public readonly IReadOnlyList<(string Code, int Quantity)> Stock;

            public Warehouse(string id, long distanceMeters, long pickingMinutes, long travelMinutes,
                IReadOnlyList<(string Code, int Quantity)> stock)
            {
                Id = id;
                DistanceMeters = distanceMeters;
                PickingMinutes = pickingMinutes;
                TravelMinutes = travelMinutes;
                Stock = stock;
            }
        }

        public readonly struct Offer
        {
            public readonly string WarehouseId;
            public readonly long DistanceMeters;
            public readonly long ArrivalMinute;

            internal Offer(Warehouse warehouse, long arrivalMinute)
            {
                WarehouseId = warehouse.Id;
                DistanceMeters = warehouse.DistanceMeters;
                ArrivalMinute = arrivalMinute;
            }
        }

        // Absolute simulation minutes, inclusive deadline. Each list defines each code once.
        public static (Status Status, Offer? Offer) Select(CargoFit.Feature? declared,
            long requestMinute, long deadlineMinute, IReadOnlyList<(string Code, int Quantity)> shortages,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (requestMinute < 0 || deadlineMinute < requestMinute || shortages == null ||
                shortages.Count == 0 || warehouses == null)
                return (Status.InvalidInput, null);

            var needed = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in shortages)
                if (string.IsNullOrWhiteSpace(item.Code) || item.Quantity <= 0 ||
                    !needed.TryAdd(item.Code, item.Quantity))
                    return (Status.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var codes = new HashSet<string>(StringComparer.Ordinal);
            Offer? best = null;
            foreach (var warehouse in warehouses)
            {
                if (string.IsNullOrWhiteSpace(warehouse.Id) || !ids.Add(warehouse.Id) ||
                    warehouse.Stock == null || warehouse.DistanceMeters < 0 ||
                    warehouse.PickingMinutes < 0 || warehouse.TravelMinutes < 0 ||
                    warehouse.PickingMinutes > long.MaxValue - requestMinute)
                    return (Status.InvalidInput, null);

                long ready = requestMinute + warehouse.PickingMinutes;
                if (warehouse.TravelMinutes > long.MaxValue - ready)
                    return (Status.InvalidInput, null);
                long arrival = ready + warehouse.TravelMinutes;

                codes.Clear();
                int covered = 0;
                foreach (var item in warehouse.Stock)
                {
                    if (string.IsNullOrWhiteSpace(item.Code) || item.Quantity < 0 || !codes.Add(item.Code))
                        return (Status.InvalidInput, null);
                    if (needed.TryGetValue(item.Code, out int quantity) && item.Quantity >= quantity)
                        covered++;
                }

                if (covered != needed.Count || arrival > deadlineMinute) continue;
                if (!best.HasValue || warehouse.DistanceMeters < best.Value.DistanceMeters ||
                    (warehouse.DistanceMeters == best.Value.DistanceMeters &&
                     string.CompareOrdinal(warehouse.Id, best.Value.WarehouseId) < 0))
                    best = new Offer(warehouse, arrival);
            }

            return (best.HasValue ? Status.Selected : Status.NoSolution, best);
        }
    }
}
