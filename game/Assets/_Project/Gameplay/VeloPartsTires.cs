using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class VeloPartsTires
    {
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly int SeatMm, WidthMm, Count;

            public Lot(string id, int seatMm, int widthMm, int count)
            {
                Id = id;
                SeatMm = seatMm;
                WidthMm = widthMm;
                Count = count;
            }
        }

        public readonly struct Order
        {
            public readonly string Id;
            public readonly int Priority, SeatMm, MinWidthMm, MaxWidthMm, Count;

            public Order(string id, int priority, int seatMm, int minWidthMm, int maxWidthMm, int count)
            {
                Id = id;
                Priority = priority;
                SeatMm = seatMm;
                MinWidthMm = minWidthMm;
                MaxWidthMm = maxWidthMm;
                Count = count;
            }
        }

        public sealed class Decision
        {
            public string OrderId { get; }
            public IReadOnlyList<(string LotId, int Count)> Issued { get; }
            // Deficit at decision time. A rejected order consumes nothing.
            public int Missing { get; }

            internal Decision(string id, List<(string, int)> issued, int missing)
            {
                OrderId = id;
                Issued = issued.AsReadOnly();
                Missing = missing;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Decision> Decisions { get; }
            public IReadOnlyDictionary<string, int> Remaining { get; }

            internal Result(List<Decision> decisions, Dictionary<string, int> remaining)
            {
                Decisions = decisions.AsReadOnly();
                Remaining = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(remaining);
            }
        }

        // Higher priorities first. Quantities are bounded by individual orders, never summed across lots.
        public static (CargoFit.Verdict Status, Result Plan) Allocate(
            CargoFit.Feature? declared, IEnumerable<Lot> stock, IEnumerable<Order> orders)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            var lots = stock.OrderBy(x => x.WidthMm).ThenBy(x => x.Id, StringComparer.Ordinal).ToArray();
            foreach (var lot in lots)
            {
                if (InvalidId(lot.Id) || remaining.ContainsKey(lot.Id) ||
                    lot.SeatMm <= 0 || lot.WidthMm <= 0 || lot.Count < 0)
                    throw new ArgumentException("Invalid or duplicate tire lot.", nameof(stock));
                remaining.Add(lot.Id, lot.Count);
            }

            var bySeat = lots.ToLookup(x => x.SeatMm);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var decisions = new List<Decision>();
            foreach (var order in orders.OrderByDescending(x => x.Priority).ThenBy(x => x.Id, StringComparer.Ordinal))
            {
                if (InvalidId(order.Id) || !ids.Add(order.Id) || order.Priority < 0 ||
                    order.SeatMm <= 0 || order.MinWidthMm <= 0 ||
                    order.MaxWidthMm < order.MinWidthMm || order.Count <= 0)
                    throw new ArgumentException("Invalid or duplicate repair order.", nameof(orders));

                var picks = new List<(string LotId, int Count)>();
                int needed = order.Count;
                foreach (var lot in bySeat[order.SeatMm])
                {
                    if (lot.WidthMm < order.MinWidthMm) continue;
                    if (lot.WidthMm > order.MaxWidthMm) break;
                    int take = Math.Min(needed, remaining[lot.Id]);
                    if (take == 0) continue;
                    picks.Add((lot.Id, take));
                    needed -= take;
                    if (needed == 0) break;
                }

                if (needed == 0)
                {
                    foreach (var pick in picks)
                        remaining[pick.LotId] -= pick.Count;
                }
                else
                    picks.Clear();

                decisions.Add(new Decision(order.Id, picks, needed));
            }
            return (status, new Result(decisions, remaining));
        }

        private static bool InvalidId(string id) =>
            string.IsNullOrWhiteSpace(id) || id != id.Trim() || id.Any(char.IsControl);
    }
}
