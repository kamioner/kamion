using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleGripLots
    {
        public sealed class Result
        {
            public IReadOnlyList<(string TeamId, string LotId)> Issued { get; }
            public IReadOnlyList<(string TeamId, string Color, int Count)> Unfilled { get; }

            internal Result(List<(string, string)> issued, List<(string, string, int)> unfilled)
            {
                Issued = issued.AsReadOnly();
                Unfilled = unfilled.AsReadOnly();
            }
        }

        // One order per team. A missing color is a shortage, not an invalid reference.
        public static (CargoFit.Verdict Status, Result Value) Allocate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string LotId, string Color, int Count)> lots,
            IReadOnlyList<(string TeamId, string Color, int Count)> orders)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            Validate(lots, nameof(lots));
            Validate(orders, nameof(orders));

            var remaining = new int[lots.Count];
            for (int i = 0; i < lots.Count; i++) remaining[i] = lots[i].Count;

            var issued = new List<(string, string)>();
            var unfilled = new List<(string, string, int)>();
            foreach (var order in orders)
            {
                int best = -1;
                for (int i = 0; i < lots.Count; i++)
                {
                    if (lots[i].Color != order.Color || remaining[i] < order.Count) continue;
                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] &&
                         string.CompareOrdinal(lots[i].LotId, lots[best].LotId) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    unfilled.Add(order);
                    continue;
                }

                remaining[best] = checked(remaining[best] - order.Count);
                issued.Add((order.TeamId, lots[best].LotId));
            }
            return (status, new Result(issued, unfilled));
        }

        private static void Validate(IReadOnlyList<(string Id, string Color, int Count)> rows, string parameter)
        {
            if (rows == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || !ids.Add(row.Id))
                    throw new ArgumentException("Expected a nonblank, unique ID.", parameter);
                if (string.IsNullOrWhiteSpace(row.Color))
                    throw new ArgumentException("Missing color.", parameter);
                if (row.Count <= 0)
                    throw new ArgumentOutOfRangeException(parameter, "Expected a positive grip count.");
            }
        }
    }
}
