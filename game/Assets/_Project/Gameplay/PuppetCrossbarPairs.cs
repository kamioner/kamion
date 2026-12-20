using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetCrossbarPairs
    {
        public enum Kind { Crossbar, LineSet }

        public readonly struct Lot
        {
            public readonly string Id;
            public readonly Kind Item;
            public readonly string ControlId;
            public readonly int LengthMm;
            public readonly int Count;

            public Lot(string id, Kind item, string controlId, int lengthMm, int count)
            {
                Id = id;
                Item = item;
                ControlId = controlId;
                LengthMm = lengthMm;
                Count = count;
            }
        }

        public sealed class Result
        {
            public readonly long PairCount;
            public readonly IReadOnlyList<(string CrossbarId, string LineSetId, int Count)> Pairs;
            public readonly IReadOnlyList<Lot> Leftovers;

            internal Result(long count, List<(string, string, int)> pairs, List<Lot> leftovers)
            {
                PairCount = count;
                Pairs = pairs.AsReadOnly();
                Leftovers = leftovers.AsReadOnly();
            }
        }

        // Invalid inventory throws. Valid but unmatched stock returns zero pairs and all leftovers.
        public static (CargoFit.Verdict Status, Result Value) Match(
            CargoFit.Feature? declared, IReadOnlyList<Lot> stock)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var lots = new Lot[stock.Count];
            for (int i = 0; i < lots.Length; i++)
            {
                var lot = stock[i];
                if (string.IsNullOrWhiteSpace(lot.Id) || !ids.Add(lot.Id) ||
                    string.IsNullOrWhiteSpace(lot.ControlId) ||
                    (lot.Item != Kind.Crossbar && lot.Item != Kind.LineSet) ||
                    lot.LengthMm <= 0 || lot.Count <= 0)
                    throw new ArgumentException($"Invalid or duplicate lot at index {i}.", nameof(stock));
                lots[i] = lot;
            }

            Array.Sort(lots, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            var lines = new Dictionary<(string, int), Queue<int>>();
            var remaining = new int[lots.Length];
            for (int i = 0; i < lots.Length; i++)
            {
                var lot = lots[i];
                remaining[i] = lot.Count;
                if (lot.Item != Kind.LineSet) continue;
                var key = (lot.ControlId, lot.LengthMm);
                if (!lines.TryGetValue(key, out var queue))
                    lines.Add(key, queue = new Queue<int>());
                queue.Enqueue(i);
            }

            // Each key is independent. Exhaust either side to attain the minimum of both totals.
            var pairs = new List<(string, string, int)>();
            long total = 0;
            for (int i = 0; i < lots.Length; i++)
            {
                var bar = lots[i];
                if (bar.Item != Kind.Crossbar ||
                    !lines.TryGetValue((bar.ControlId, bar.LengthMm), out var queue)) continue;
                while (remaining[i] > 0 && queue.Count > 0)
                {
                    int j = queue.Peek();
                    int count = Math.Min(remaining[i], remaining[j]);
                    pairs.Add((bar.Id, lots[j].Id, count));
                    total = checked(total + count);
                    remaining[i] -= count;
                    remaining[j] -= count;
                    if (remaining[j] == 0) queue.Dequeue();
                }
            }

            var leftovers = new List<Lot>();
            for (int i = 0; i < lots.Length; i++)
            {
                var lot = lots[i];
                if (remaining[i] > 0)
                    leftovers.Add(new Lot(lot.Id, lot.Item, lot.ControlId, lot.LengthMm, remaining[i]));
            }
            return (status, new Result(total, pairs, leftovers));
        }
    }
}
