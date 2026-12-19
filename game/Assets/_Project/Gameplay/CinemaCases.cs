using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaCases
    {
        public readonly struct Lens
        {
            public string Id { get; }
            public IReadOnlyList<string> CaseIds { get; }

            public Lens(string id, IReadOnlyList<string> caseIds)
            {
                Id = id;
                CaseIds = caseIds;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string LensId, string CaseId)> Pairs { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Result(List<(string, string)> pairs, List<string> missing)
            {
                Pairs = pairs.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // Invalid definitions throw. A valid shortage still returns a maximum matching.
        public static (CargoFit.Verdict Status, Result Assignment) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Lens> lenses, IReadOnlyList<string> cases)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (lenses == null) throw new ArgumentNullException(nameof(lenses));
            var inventory = UniqueIds(cases);
            var graph = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var lens in lenses)
            {
                ValidateId(lens.Id);
                var choices = UniqueIds(lens.CaseIds);
                if (!choices.IsSubsetOf(inventory))
                    throw new ArgumentException("Undefined case ID.", nameof(lenses));
                graph.Add(lens.Id, choices);
            }

            var owner = new Dictionary<string, string>(StringComparer.Ordinal);
            var assigned = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string lens in graph.Keys)
                Augment(lens, graph, owner, assigned);

            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            foreach (string lens in graph.Keys)
            {
                if (assigned.TryGetValue(lens, out string box)) pairs.Add((lens, box));
                else missing.Add(lens);
            }
            return (status, new Result(pairs, missing));
        }

        // Breadth-first search. Commit the entire path only after finding a free case.
        private static void Augment(string start, SortedDictionary<string, SortedSet<string>> graph,
            Dictionary<string, string> owner, Dictionary<string, string> assigned)
        {
            var via = new Dictionary<string, string>(StringComparer.Ordinal);
            var pending = new Queue<string>();
            pending.Enqueue(start);
            while (pending.Count > 0)
            {
                string lens = pending.Dequeue();
                foreach (string candidate in graph[lens])
                {
                    if (via.ContainsKey(candidate)) continue;
                    via.Add(candidate, lens);
                    if (owner.TryGetValue(candidate, out string current))
                    {
                        pending.Enqueue(current);
                        continue;
                    }

                    string box = candidate;
                    while (true)
                    {
                        string next = via[box];
                        assigned.TryGetValue(next, out string previous);
                        assigned[next] = box;
                        owner[box] = next;
                        if (next == start) return;
                        box = previous;
                    }
                }
            }
        }

        private static SortedSet<string> UniqueIds(IReadOnlyList<string> ids)
        {
            if (ids == null) throw new ArgumentNullException(nameof(ids));
            var result = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                ValidateId(id);
                if (!result.Add(id)) throw new ArgumentException("Duplicate case ID.", nameof(ids));
            }
            return result;
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Invalid ID.", nameof(id));
        }
    }
}
