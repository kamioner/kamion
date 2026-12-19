using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoCradle
    {
        public sealed class Plan
        {
            public IReadOnlyList<(string Pallet, string Cradle)> Assignments { get; }
            public IReadOnlyList<string> SecondTrip { get; }

            internal Plan(List<(string, string)> pairs, List<string> remaining)
            {
                Assignments = pairs.AsReadOnly();
                SecondTrip = remaining.AsReadOnly();
            }
        }

        // Invalid definitions throw. A shortage is a valid plan with a second trip.
        public static (CargoFit.Verdict Status, Plan Result) Assign(
            CargoFit.Feature? declared, IEnumerable<string> cradles,
            IEnumerable<(string Id, IEnumerable<string> Compatible)> pallets)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (pallets == null) throw new ArgumentNullException(nameof(pallets));

            var available = UniqueIds(cradles, nameof(cradles));
            var graph = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var pallet in pallets)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || graph.ContainsKey(pallet.Id))
                    throw new ArgumentException("Invalid or repeated pallet ID.", nameof(pallets));
                var options = UniqueIds(pallet.Compatible, nameof(pallets));
                if (!options.IsSubsetOf(available))
                    throw new ArgumentException("Unknown cradle ID.", nameof(pallets));
                graph.Add(pallet.Id, options);
            }

            var owner = new Dictionary<string, string>(StringComparer.Ordinal);
            var assigned = new Dictionary<string, string>(StringComparer.Ordinal);
            var remaining = new List<string>();
            foreach (string id in graph.Keys)
                if (!Augment(id, graph, owner, assigned)) remaining.Add(id);

            var pairs = new List<(string, string)>();
            foreach (string id in graph.Keys)
                if (assigned.TryGetValue(id, out string cradle)) pairs.Add((id, cradle));
            return (status, new Plan(pairs, remaining));
        }

        static SortedSet<string> UniqueIds(IEnumerable<string> ids, string parameter)
        {
            if (ids == null) throw new ArgumentNullException(parameter);
            var result = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (string.IsNullOrWhiteSpace(id) || !result.Add(id))
                    throw new ArgumentException("Invalid or repeated cradle ID.", parameter);
            return result;
        }

        static bool Augment(string start, SortedDictionary<string, SortedSet<string>> graph,
            Dictionary<string, string> owner, Dictionary<string, string> assigned)
        {
            var queue = new Queue<string>();
            var parent = new Dictionary<string, string>(StringComparer.Ordinal);
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                string pallet = queue.Dequeue();
                foreach (string cradle in graph[pallet])
                {
                    if (parent.ContainsKey(cradle)) continue;
                    parent.Add(cradle, pallet);
                    if (owner.TryGetValue(cradle, out string previous))
                    {
                        queue.Enqueue(previous);
                        continue;
                    }

                    // Flip the alternating path only after reaching a free cradle.
                    string next = cradle;
                    while (true)
                    {
                        string id = parent[next];
                        assigned.TryGetValue(id, out string old);
                        assigned[id] = next;
                        owner[next] = id;
                        if (id == start) return true;
                        next = old;
                    }
                }
            }
            return false;
        }
    }
}
