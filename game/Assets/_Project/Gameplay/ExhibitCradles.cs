using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitCradles
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Complete, Shortage }

        public readonly struct Item
        {
            public readonly string Id;
            public readonly string Series;
            public readonly long LengthMm;

            public Item(string id, string series, long lengthMm)
            {
                Id = id;
                Series = series;
                LengthMm = lengthMm;
            }
        }

        // Supply only free cradles. IDs must be unique within each input.
        public static (Outcome Status, IReadOnlyList<(string WorkId, string CradleId)> Pairs,
            IReadOnlyList<string> Missing) Match(CargoFit.Feature? declared,
            IEnumerable<Item> works, IEnumerable<Item> freeCradles)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, pairs, missing);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, pairs, missing);

            if (!TryOrder(works, out var requests) || !TryOrder(freeCradles, out var stock))
                return (Outcome.InvalidInput, pairs, missing);

            var shortestFirst = Comparer<Item>.Create((a, b) =>
                a.LengthMm != b.LengthMm ? a.LengthMm.CompareTo(b.LengthMm)
                    : string.CompareOrdinal(a.Id, b.Id));
            var available = new Dictionary<string, SortedSet<Item>>(StringComparer.Ordinal);
            int next = 0;
            foreach (var work in requests)
            {
                // As requests get shorter, every unused candidate remains long enough.
                while (next < stock.Count && stock[next].LengthMm >= work.LengthMm)
                {
                    var cradle = stock[next++];
                    if (!available.TryGetValue(cradle.Series, out var pool))
                        available.Add(cradle.Series, pool = new SortedSet<Item>(shortestFirst));
                    pool.Add(cradle);
                }

                if (!available.TryGetValue(work.Series, out var candidates) || candidates.Count == 0)
                {
                    missing.Add(work.Id);
                    continue;
                }

                var best = candidates.Min;
                candidates.Remove(best);
                pairs.Add((work.Id, best.Id));
            }
            return (missing.Count == 0 ? Outcome.Complete : Outcome.Shortage, pairs, missing);
        }

        private static bool TryOrder(IEnumerable<Item> source, out List<Item> ordered)
        {
            ordered = new List<Item>();
            if (source == null) return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in source)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.Series)
                    || item.LengthMm < 0 || !ids.Add(item.Id))
                    return false;
                ordered.Add(item);
            }
            ordered.Sort((a, b) => a.LengthMm != b.LengthMm
                ? b.LengthMm.CompareTo(a.LengthMm) : string.CompareOrdinal(a.Id, b.Id));
            return true;
        }
    }
}
