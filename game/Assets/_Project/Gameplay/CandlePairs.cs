using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandlePairs
    {
        public readonly struct Pair
        {
            public readonly string LanternId;
            public readonly string InsertId;

            public Pair(string lanternId, string insertId)
            {
                LanternId = lanternId;
                InsertId = insertId;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Pair> Pairs { get; }
            public IReadOnlyList<string> FreeLanterns { get; }
            public IReadOnlyList<string> FreeInserts { get; }

            internal Result(List<Pair> pairs, List<string> lanterns, List<string> inserts)
            {
                Pairs = pairs.AsReadOnly();
                FreeLanterns = lanterns.AsReadOnly();
                FreeInserts = inserts.AsReadOnly();
            }
        }

        // Invalid definitions throw only after the pallet check. Zero pairs is a valid result.
        public static (CargoFit.Verdict Status, Result Matching) Match(CargoFit.Feature? declared,
            IReadOnlyList<string> lanterns, IReadOnlyList<string> inserts, IReadOnlyList<Pair> allowed)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            var left = Validate(lanterns, nameof(lanterns));
            var right = Validate(inserts, nameof(inserts));
            if (allowed == null) throw new ArgumentNullException(nameof(allowed));
            var edges = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (string id in left) edges.Add(id, new SortedSet<string>(StringComparer.Ordinal));
            foreach (var pair in allowed)
            {
                if (pair.LanternId == null || !edges.TryGetValue(pair.LanternId, out var options)
                    || !right.Contains(pair.InsertId))
                    throw new ArgumentException("Unknown lantern or insert.", nameof(allowed));
                if (!options.Add(pair.InsertId))
                    throw new ArgumentException("Duplicate pair.", nameof(allowed));
            }

            var assigned = new Dictionary<string, string>(StringComparer.Ordinal);
            var owner = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string id in left) Augment(id, edges, assigned, owner);

            var pairs = new List<Pair>();
            var free = new List<string>();
            foreach (string id in left)
            {
                if (assigned.TryGetValue(id, out string insert)) pairs.Add(new Pair(id, insert));
                else free.Add(id);
            }
            right.ExceptWith(owner.Keys);
            return (status, new Result(pairs, free, new List<string>(right)));
        }

        static SortedSet<string> Validate(IReadOnlyList<string> ids, string name)
        {
            if (ids == null) throw new ArgumentNullException(name);
            var unique = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (string.IsNullOrWhiteSpace(id) || !unique.Add(id))
                    throw new ArgumentException("Empty or duplicate ID.", name);
            return unique;
        }

        // Shortest alternating path first, ordinal traversal for ties. No recursive stack.
        static void Augment(string start, Dictionary<string, SortedSet<string>> edges,
            Dictionary<string, string> assigned, Dictionary<string, string> owner)
        {
            var queue = new Queue<string>();
            var via = new Dictionary<string, string>(StringComparer.Ordinal);
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                string lantern = queue.Dequeue();
                foreach (string insert in edges[lantern])
                {
                    if (!via.TryAdd(insert, lantern)) continue;
                    if (owner.TryGetValue(insert, out string next))
                    {
                        queue.Enqueue(next);
                        continue;
                    }

                    // Flip the path back to the previously unmatched lantern.
                    string current = insert;
                    while (true)
                    {
                        string id = via[current];
                        assigned.TryGetValue(id, out string previous);
                        assigned[id] = current;
                        owner[current] = id;
                        if (id == start) return;
                        current = previous;
                    }
                }
            }
        }
    }
}
