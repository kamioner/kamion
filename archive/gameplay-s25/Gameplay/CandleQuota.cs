using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleQuota
    {
        public readonly struct Order
        {
            public readonly string StandId;
            public readonly int Cartons;

            public Order(string standId, int cartons)
            {
                StandId = standId;
                Cartons = cartons;
            }
        }

        public sealed class Result
        {
            public IReadOnlyDictionary<string, int> Allocations { get; }
            public int Remaining { get; }

            internal Result(SortedDictionary<string, int> allocations, int remaining)
            {
                Allocations = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(allocations);
                Remaining = remaining;
            }
        }

        // A blocked trip has no result. Invalid compatible trips throw ArgumentException.
        public static (CargoFit.Verdict Status, Result Distribution) Allocate(
            CargoFit.Feature? declared, int available, IReadOnlyList<Order> orders)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (available < 0) throw new ArgumentOutOfRangeException(nameof(available));
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var allocations = new SortedDictionary<string, int>(StringComparer.Ordinal);
            long demand = 0;
            foreach (var order in orders)
            {
                if (string.IsNullOrWhiteSpace(order.StandId))
                    throw new ArgumentException("Missing stand ID.", nameof(orders));
                if (order.Cartons < 0)
                    throw new ArgumentOutOfRangeException(nameof(orders));
                if (allocations.ContainsKey(order.StandId))
                    throw new ArgumentException("Duplicate stand ID.", nameof(orders));
                allocations.Add(order.StandId, order.Cartons);
                demand = checked(demand + order.Cartons);
            }

            if (available >= demand)
                return (status, new Result(allocations, available - (int)demand));

            // In shortage every positive remainder can receive one more carton within its cap.
            var remainders = new List<(string Id, long Value)>();
            int left = available;
            foreach (var order in orders)
            {
                long numerator = (long)available * order.Cartons;
                int whole = (int)(numerator / demand);
                allocations[order.StandId] = whole;
                left -= whole;
                long remainder = numerator % demand;
                if (remainder > 0) remainders.Add((order.StandId, remainder));
            }

            remainders.Sort((a, b) =>
            {
                int comparison = b.Value.CompareTo(a.Value);
                return comparison != 0 ? comparison : string.CompareOrdinal(a.Id, b.Id);
            });
            for (int i = 0; i < left; i++)
                allocations[remainders[i].Id]++;

            return (status, new Result(allocations, 0));
        }
    }
}
