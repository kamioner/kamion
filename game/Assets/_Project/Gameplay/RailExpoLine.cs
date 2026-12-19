using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoLine
    {
        public readonly struct Segment
        {
            public readonly string Id, From, To;
            public readonly long LengthMm;

            public Segment(string id, string from, string to, long lengthMm)
            {
                Id = id;
                From = from;
                To = to;
                LengthMm = lengthMm;
            }
        }

        public enum Outcome { Blocked, InvalidData, Unreachable, Overflow, Success }

        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<string> Ids, long? TotalMm)
            Select(CargoFit.Feature? declared, string entrance, string exit, IReadOnlyList<Segment> segments)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null, null);
            if (segments == null || string.IsNullOrWhiteSpace(entrance) || string.IsNullOrWhiteSpace(exit))
                return (fit, Outcome.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var incoming = new Dictionary<string, List<Segment>>(StringComparer.Ordinal);
            foreach (var s in segments)
            {
                if (string.IsNullOrWhiteSpace(s.Id) || !ids.Add(s.Id) || s.LengthMm <= 0 ||
                    string.IsNullOrWhiteSpace(s.From) || string.IsNullOrWhiteSpace(s.To))
                    return (fit, Outcome.InvalidData, null, null);
                if (!incoming.TryGetValue(s.To, out var edges))
                    incoming.Add(s.To, edges = new List<Segment>());
                edges.Add(s);
            }

            // Reverse Dijkstra. Decimal holds even int.MaxValue segments of long.MaxValue mm.
            var distance = new Dictionary<string, decimal>(StringComparer.Ordinal) { [exit] = 0 };
            var next = new Dictionary<string, Segment>(StringComparer.Ordinal);
            var queue = new SortedSet<(decimal Mm, string Code)>(
                Comparer<(decimal Mm, string Code)>.Create((a, b) =>
                    a.Mm != b.Mm ? a.Mm.CompareTo(b.Mm) : string.CompareOrdinal(a.Code, b.Code)));
            queue.Add((0, exit));
            while (queue.Count > 0)
            {
                var current = queue.Min;
                queue.Remove(current);
                if (current.Code == entrance) break;
                if (!incoming.TryGetValue(current.Code, out var edges)) continue;
                foreach (var s in edges)
                {
                    decimal cost = current.Mm + s.LengthMm;
                    if (distance.TryGetValue(s.From, out var old))
                    {
                        if (cost > old) continue;
                        // Unique IDs decide the first difference. Positive lengths ensure
                        // all optimal suffixes are settled before their predecessor.
                        if (cost == old)
                        {
                            if (string.CompareOrdinal(s.Id, next[s.From].Id) < 0) next[s.From] = s;
                            continue;
                        }
                        queue.Remove((old, s.From));
                    }
                    distance[s.From] = cost;
                    next[s.From] = s;
                    queue.Add((cost, s.From));
                }
            }

            if (!distance.TryGetValue(entrance, out var total))
                return (fit, Outcome.Unreachable, null, null);
            if (total > long.MaxValue)
                return (fit, Outcome.Overflow, null, null);

            var path = new List<string>();
            for (string code = entrance; code != exit;)
            {
                var edge = next[code];
                path.Add(edge.Id);
                code = edge.To;
            }
            return (fit, Outcome.Success, path.AsReadOnly(), (long)total);
        }
    }
}
