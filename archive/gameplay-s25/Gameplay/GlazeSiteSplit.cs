using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeSiteSplit
    {
        public readonly struct Order
        {
            public readonly string FloorId;
            public readonly int Cartons;

            public Order(string floorId, int cartons)
            {
                FloorId = floorId;
                Cartons = cartons;
            }
        }

        public readonly struct Allocation
        {
            public readonly string FloorId;
            public readonly int Assigned;
            public readonly int Missing;

            internal Allocation(Order order, int assigned)
            {
                FloorId = order.FloorId;
                Assigned = assigned;
                Missing = order.Cartons - assigned;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Allocation> Floors { get; }
            public int Free { get; }

            internal Result(Allocation[] floors, int free)
            {
                Floors = Array.AsReadOnly(floors);
                Free = free;
            }
        }

        // One batch per call. Invalid orders throw only after pallet compatibility is confirmed.
        public static (CargoFit.Verdict Status, Result Split) Allocate(
            CargoFit.Feature? declared, int available, IReadOnlyList<Order> orders)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (available < 0) throw new ArgumentOutOfRangeException(nameof(available));
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long demand = 0;
            for (int i = 0; i < orders.Count; i++)
            {
                var order = orders[i];
                if (string.IsNullOrWhiteSpace(order.FloorId) || !ids.Add(order.FloorId))
                    throw new ArgumentException("Expected unique, nonblank floor IDs.", nameof(orders));
                if (order.Cartons < 0)
                    throw new ArgumentOutOfRangeException(nameof(orders), "Negative carton count.");
                demand = checked(demand + order.Cartons);
            }

            var floors = new Allocation[orders.Count];
            if (available >= demand)
            {
                for (int i = 0; i < floors.Length; i++)
                    floors[i] = new Allocation(orders[i], orders[i].Cartons);
                return (fit.Status, new Result(floors, available - (int)demand));
            }

            int remaining = available;
            var ranking = new List<(int Index, long Remainder)>();
            for (int i = 0; i < floors.Length; i++)
            {
                var order = orders[i];
                long numerator = (long)available * order.Cartons;
                int assigned = checked((int)(numerator / demand));
                floors[i] = new Allocation(order, assigned);
                remaining -= assigned;
                long remainder = numerator % demand;
                if (remainder > 0) ranking.Add((i, remainder));
            }

            // Only fractional quotas can gain a carton. Keep the output in input order.
            ranking.Sort((a, b) =>
            {
                int byRemainder = b.Remainder.CompareTo(a.Remainder);
                return byRemainder != 0 ? byRemainder :
                    string.CompareOrdinal(floors[a.Index].FloorId, floors[b.Index].FloorId);
            });
            for (int j = 0; j < remaining; j++)
            {
                int i = ranking[j].Index;
                floors[i] = new Allocation(orders[i], floors[i].Assigned + 1);
            }
            return (fit.Status, new Result(floors, 0));
        }
    }
}
