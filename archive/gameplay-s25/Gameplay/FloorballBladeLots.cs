using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FloorballBladeLots
    {
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly string Color;
            public readonly int Count;

            public Lot(string id, string color, int count)
            {
                Id = id;
                Color = color;
                Count = count;
            }
        }

        public readonly struct Order
        {
            public readonly string TeamId;
            public readonly string Color;
            public readonly int Count;

            public Order(string teamId, string color, int count)
            {
                TeamId = teamId;
                Color = color;
                Count = count;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string TeamId, string LotId)> Issued { get; }
            public IReadOnlyList<Order> Unfilled { get; }

            internal Result(List<(string, string)> issued, List<Order> unfilled)
            {
                Issued = issued.AsReadOnly();
                Unfilled = unfilled.AsReadOnly();
            }
        }

        // One order per team. Invalid input throws, shortages remain in Unfilled.
        public static (CargoFit.Verdict Status, Result Allocation) Allocate(
            CargoFit.Feature? declared, IReadOnlyList<Lot> lots, IReadOnlyList<Order> orders)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (lots == null) throw new ArgumentNullException(nameof(lots));
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var lotIds = new HashSet<string>(StringComparer.Ordinal);
            var remaining = new int[lots.Count];
            for (int i = 0; i < lots.Count; i++)
            {
                var lot = lots[i];
                Validate(lot.Id, lot.Color, lot.Count, lotIds, nameof(lots));
                remaining[i] = lot.Count;
            }

            var teams = new HashSet<string>(StringComparer.Ordinal);
            var issued = new List<(string, string)>();
            var unfilled = new List<Order>();
            foreach (var order in orders)
            {
                Validate(order.TeamId, order.Color, order.Count, teams, nameof(orders));
                int best = -1;
                for (int i = 0; i < lots.Count; i++)
                {
                    if (lots[i].Color != order.Color || remaining[i] < order.Count) continue;
                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] &&
                         string.CompareOrdinal(lots[i].Id, lots[best].Id) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    unfilled.Add(order);
                    continue;
                }

                remaining[best] = checked(remaining[best] - order.Count);
                issued.Add((order.TeamId, lots[best].Id));
            }
            return (status, new Result(issued, unfilled));
        }

        private static void Validate(string id, string color, int count, HashSet<string> ids, string source)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(color) || count <= 0)
                throw new ArgumentException("Expected an ID, color and positive blade count.", source);
            if (!ids.Add(id)) throw new ArgumentException("Duplicate ID: " + id, source);
        }
    }
}
