using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferWalk
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoPath, Overflow, Found }

        public readonly struct Edge
        {
            public readonly string From, To;
            public readonly long Meters;
            public readonly bool Closed;

            public Edge(string from, string to, long meters, bool closed = false)
            {
                From = from;
                To = to;
                Meters = meters;
                Closed = closed;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? Meters;
            public readonly IReadOnlyList<string> Nodes;

            internal Result(Status state, long? meters = null, List<string> nodes = null)
            {
                State = state;
                Meters = meters;
                Nodes = nodes == null ? (IReadOnlyList<string>)Array.Empty<string>() : nodes.AsReadOnly();
            }
        }

        // Closed opisuje stan przejścia w chwili zapytania.
        public static Result Find(CargoFit.Feature? declared, string start, string goal,
            IReadOnlyList<Edge> edges)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (edges == null || string.IsNullOrWhiteSpace(start) || string.IsNullOrWhiteSpace(goal))
                return new Result(Status.InvalidInput);

            var ids = StringComparer.Ordinal;
            var incoming = new Dictionary<string, List<Edge>>(ids);
            foreach (var edge in edges)
            {
                if (edge.Meters <= 0 || string.IsNullOrWhiteSpace(edge.From) ||
                    string.IsNullOrWhiteSpace(edge.To))
                    return new Result(Status.InvalidInput);
                if (edge.Closed) continue;
                if (!incoming.TryGetValue(edge.To, out var list))
                    incoming.Add(edge.To, list = new List<Edge>());
                list.Add(edge);
            }

            // Suma najwyżej int.MaxValue wag long mieści się dokładnie w decimal.
            var distance = new Dictionary<string, decimal>(ids) { [goal] = 0 };
            var next = new Dictionary<string, string>(ids);
            var queue = new SortedSet<(decimal Cost, string Id)>(
                Comparer<(decimal Cost, string Id)>.Create((a, b) =>
                    a.Cost != b.Cost ? a.Cost.CompareTo(b.Cost) : ids.Compare(a.Id, b.Id)));
            queue.Add((0, goal));
            while (queue.Count > 0)
            {
                var current = queue.Min;
                queue.Remove(current);
                if (ids.Equals(current.Id, start)) break;
                if (!incoming.TryGetValue(current.Id, out var predecessors)) continue;
                foreach (var edge in predecessors)
                {
                    decimal cost = current.Cost + edge.Meters;
                    if (distance.TryGetValue(edge.From, out var old))
                    {
                        if (cost > old) continue;
                        // Dodatnie wagi gwarantują, że wszystkie optymalne następniki
                        // zostaną rozpatrzone przed zdjęciem poprzednika z kolejki.
                        if (cost == old)
                        {
                            if (ids.Compare(current.Id, next[edge.From]) < 0)
                                next[edge.From] = current.Id;
                            continue;
                        }
                        queue.Remove((old, edge.From));
                    }
                    distance[edge.From] = cost;
                    next[edge.From] = current.Id;
                    queue.Add((cost, edge.From));
                }
            }

            if (!distance.TryGetValue(start, out var total)) return new Result(Status.NoPath);
            if (total > long.MaxValue) return new Result(Status.Overflow);
            var path = new List<string> { start };
            while (!ids.Equals(start, goal))
            {
                start = next[start];
                path.Add(start);
            }
            return new Result(Status.Found, (long)total, path);
        }
    }
}
