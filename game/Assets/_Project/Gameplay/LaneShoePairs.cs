using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneShoePairs
    {
        public enum Side { Left, Right }

        public sealed class Dispatch
        {
            public IReadOnlyList<(string OrderId, string LeftId, string RightId)> Issued { get; }
            public IReadOnlyList<(string Id, string Model, int Size, Side Side)> Remaining { get; }
            public IReadOnlyList<(string OrderId, int Pairs)> Shortages { get; }

            internal Dispatch(List<(string, string, string)> issued,
                List<(string, string, int, Side)> remaining, List<(string, int)> shortages)
            {
                Issued = issued.AsReadOnly();
                Remaining = remaining.AsReadOnly();
                Shortages = shortages.AsReadOnly();
            }
        }

        // Invalid definitions throw. A valid but incomplete delivery retains its partial dispatch.
        public static (CargoFit.Verdict Status, Dispatch Result) Issue(CargoFit.Feature? declared,
            IReadOnlyList<(string Id, string Model, int Size, Side Side)> shoes,
            IReadOnlyList<(string Id, string Model, int Size, int Pairs)> orders)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (shoes == null) throw new ArgumentNullException(nameof(shoes));
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var stock = new Dictionary<(string Model, int Size, Side Side), List<string>>();
            var remainingIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var shoe in shoes)
            {
                Validate(shoe.Id, shoe.Model, shoe.Size, remainingIds, nameof(shoes));
                if (shoe.Side != Side.Left && shoe.Side != Side.Right)
                    throw new ArgumentOutOfRangeException(nameof(shoes));

                var key = (shoe.Model, shoe.Size, shoe.Side);
                if (!stock.TryGetValue(key, out var ids))
                    stock.Add(key, ids = new List<string>());
                ids.Add(shoe.Id);
            }

            // Pop the lowest ordinal ID from the end without shifting the list.
            foreach (var ids in stock.Values)
                ids.Sort((a, b) => string.CompareOrdinal(b, a));

            var orderIds = new HashSet<string>(StringComparer.Ordinal);
            var issued = new List<(string, string, string)>();
            var shortages = new List<(string, int)>();
            foreach (var order in orders)
            {
                Validate(order.Id, order.Model, order.Size, orderIds, nameof(orders));
                if (order.Pairs <= 0) throw new ArgumentOutOfRangeException(nameof(orders));

                stock.TryGetValue((order.Model, order.Size, Side.Left), out var left);
                stock.TryGetValue((order.Model, order.Size, Side.Right), out var right);
                // No demand sum or multiplication. Work is bounded by actual stock.
                int count = Math.Min(order.Pairs, Math.Min(left?.Count ?? 0, right?.Count ?? 0));
                for (int i = 0; i < count; i++)
                    issued.Add((order.Id, Take(left), Take(right)));
                if (count < order.Pairs)
                    shortages.Add((order.Id, order.Pairs - count));
            }

            var remaining = new List<(string, string, int, Side)>();
            foreach (var shoe in shoes)
                if (remainingIds.Contains(shoe.Id)) remaining.Add(shoe);
            return (fit.Status, new Dispatch(issued, remaining, shortages));

            string Take(List<string> ids)
            {
                int last = ids.Count - 1;
                string id = ids[last];
                ids.RemoveAt(last);
                remainingIds.Remove(id);
                return id;
            }
        }

        static void Validate(string id, string model, int size, HashSet<string> ids, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(model))
                throw new ArgumentException("ID and model are required.", parameter);
            if (size <= 0) throw new ArgumentOutOfRangeException(parameter);
            if (!ids.Add(id)) throw new ArgumentException("Duplicate ID.", parameter);
        }
    }
}
