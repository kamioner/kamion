using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoCircuit
    {
        public sealed class Report
        {
            public IReadOnlyList<IReadOnlyList<string>> Components { get; }
            public IReadOnlyList<string> NonDegreeTwoIds { get; }
            public bool IsSingleCircuit => Components.Count == 1 && NonDegreeTwoIds.Count == 0;

            internal Report(List<IReadOnlyList<string>> components, List<string> exceptions)
            {
                Components = components.AsReadOnly();
                NonDegreeTwoIds = exceptions.AsReadOnly();
            }
        }

        // Invalid definitions throw ArgumentException. A valid open track still yields a report.
        public static (CargoFit.Verdict Status, Report Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> moduleIds,
            IReadOnlyList<(string A, string B)> edges)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (moduleIds == null) throw new ArgumentNullException(nameof(moduleIds));
            if (edges == null) throw new ArgumentNullException(nameof(edges));
            if (moduleIds.Count == 0) throw new ArgumentException("No modules.", nameof(moduleIds));

            var graph = new SortedDictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (string id in moduleIds)
            {
                if (string.IsNullOrWhiteSpace(id) || graph.ContainsKey(id))
                    throw new ArgumentException("Blank or duplicate module ID.", nameof(moduleIds));
                graph.Add(id, new HashSet<string>(StringComparer.Ordinal));
            }

            foreach (var (a, b) in edges)
            {
                if (a == null || b == null || !graph.TryGetValue(a, out var left) ||
                    !graph.TryGetValue(b, out var right))
                    throw new ArgumentException("Unknown module.", nameof(edges));
                if (a == b) throw new ArgumentException("Self-loop.", nameof(edges));
                if (!left.Add(b)) throw new ArgumentException("Duplicate edge.", nameof(edges));
                right.Add(a);
            }

            var components = new List<IReadOnlyList<string>>();
            var exceptions = new List<string>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var pending = new Stack<string>();
            foreach (var module in graph)
            {
                if (module.Value.Count != 2) exceptions.Add(module.Key);
                if (!visited.Add(module.Key)) continue;

                var members = new List<string>();
                pending.Push(module.Key);
                while (pending.Count > 0)
                {
                    string current = pending.Pop();
                    members.Add(current);
                    foreach (string neighbor in graph[current])
                        if (visited.Add(neighbor)) pending.Push(neighbor);
                }
                members.Sort(StringComparer.Ordinal);
                components.Add(members.AsReadOnly());
            }
            return (status, new Report(components, exceptions));
        }
    }
}
