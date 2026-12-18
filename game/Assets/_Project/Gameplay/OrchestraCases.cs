using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraCases
    {
        public readonly struct Instrument
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> AllowedCaseIds;

            public Instrument(string id, IReadOnlyList<string> allowedCaseIds)
            {
                Id = id;
                AllowedCaseIds = allowedCaseIds;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string InstrumentId, string CaseId)> Pairs { get; }
            public IReadOnlyList<string> UnmatchedIds { get; }

            internal Plan(List<(string, string)> pairs, List<string> unmatched)
            {
                Pairs = pairs.AsReadOnly();
                UnmatchedIds = unmatched.AsReadOnly();
            }
        }

        // Invalid definitions throw ArgumentException. A shortage is a valid partial plan.
        public static (CargoFit.Verdict Status, Plan Allocation) Match(
            CargoFit.Feature? declared, IReadOnlyList<Instrument> instruments,
            IReadOnlyList<string> caseIds)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (instruments == null) throw new ArgumentNullException(nameof(instruments));
            if (caseIds == null) throw new ArgumentNullException(nameof(caseIds));

            var cases = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in caseIds)
                if (string.IsNullOrWhiteSpace(id) || !cases.Add(id))
                    throw new ArgumentException("Empty or duplicate case ID.", nameof(caseIds));

            var graph = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var instrument in instruments)
            {
                if (string.IsNullOrWhiteSpace(instrument.Id) || graph.ContainsKey(instrument.Id))
                    throw new ArgumentException("Empty or duplicate instrument ID.", nameof(instruments));
                if (instrument.AllowedCaseIds == null)
                    throw new ArgumentException("Missing case list.", nameof(instruments));

                var allowed = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var id in instrument.AllowedCaseIds)
                    if (!cases.Contains(id) || !allowed.Add(id))
                        throw new ArgumentException("Unknown or duplicate case reference.", nameof(instruments));
                graph.Add(instrument.Id, allowed);
            }

            var owner = new Dictionary<string, string>(StringComparer.Ordinal);
            var assigned = new Dictionary<string, string>(StringComparer.Ordinal);
            var unmatched = new List<string>();
            foreach (var id in graph.Keys)
                if (!TryAssign(id, graph, owner, assigned))
                    unmatched.Add(id);

            var pairs = new List<(string, string)>();
            foreach (var id in graph.Keys)
                if (assigned.TryGetValue(id, out var caseId))
                    pairs.Add((id, caseId));
            return (status, new Plan(pairs, unmatched));
        }

        // BFS visits each case once. Reverse the alternating path only after finding
        // a free case, so a failed search preserves every earlier assignment.
        private static bool TryAssign(string start, SortedDictionary<string, SortedSet<string>> graph,
            Dictionary<string, string> owner, Dictionary<string, string> assigned)
        {
            var pending = new Queue<string>();
            var parent = new Dictionary<string, string>(StringComparer.Ordinal);
            pending.Enqueue(start);
            while (pending.Count > 0)
            {
                var instrument = pending.Dequeue();
                foreach (var id in graph[instrument])
                {
                    if (parent.ContainsKey(id)) continue;
                    parent.Add(id, instrument);
                    if (owner.TryGetValue(id, out var previous))
                    {
                        pending.Enqueue(previous);
                        continue;
                    }

                    var current = id;
                    while (true)
                    {
                        var next = parent[current];
                        assigned.TryGetValue(next, out var oldCase);
                        owner[current] = next;
                        assigned[next] = current;
                        if (next == start) return true;
                        current = oldCase;
                    }
                }
            }
            return false;
        }
    }
}
