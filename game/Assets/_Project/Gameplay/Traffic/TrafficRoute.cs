using System;
using System.Collections.Generic;
using Game.Core.Navigation;

namespace Game.Gameplay.Traffic
{
    // One tile and revision. A route is a sequence of directed IDs, in travel order.
    public sealed class TrafficRoute
    {
        readonly RouteGraph graph;
        readonly int revision;
        public IReadOnlyList<int> Directed { get; }

        TrafficRoute(RouteGraph graph, int revision, List<int> path)
        {
            this.graph = graph;
            this.revision = revision;
            Directed = path.AsReadOnly();
        }

        public bool IsCurrent(RouteGraph tile, int currentRevision) =>
            graph == tile && revision == currentRevision;

        // Dijkstra in metres. Keep separate arrivals at a junction for no/only turns.
        // closed contains directed IDs. Timed HGV access requires explicit clearance.
        public static bool TryFind(RouteGraph g, int revision, int start, int goal,
            TrafficProfiles.Profile profile, out TrafficRoute route,
            ISet<int> closed = null, Func<int, bool> hgvWindowOpen = null)
        {
            route = null;
            if (g == null || !profile.Valid || (uint)start >= g.NodeCount ||
                (uint)goal >= g.NodeCount) return false;

            var queue = new SortedSet<(double metres, int arrival)> { (0, -1) };
            var best = new Dictionary<int, double>();
            var previous = new Dictionary<int, int>();
            while (queue.Count > 0)
            {
                var current = queue.Min;
                queue.Remove(current);
                int incoming = current.arrival;
                int node = incoming < 0 ? start : g.EndNode(incoming);
                if (node == goal)
                {
                    var path = new List<int>();
                    for (int d = incoming; d >= 0; d = previous[d]) path.Add(d);
                    path.Reverse();
                    route = new TrafficRoute(g, revision, path);
                    return true;
                }

                for (int i = g.OutStart[node]; i < g.OutStart[node + 1]; i++)
                {
                    int d = g.OutDirected[i];
                    int e = RouteGraph.EdgeOf(d);
                    if (closed?.Contains(d) == true) continue;
                    if (incoming >= 0 && (d == (incoming ^ 1) ||
                        !g.TurnAllowed(RouteGraph.EdgeOf(incoming), node, e))) continue;
                    if (!Allowed(g, e, g.EndNode(d) == goal, profile, hgvWindowOpen)) continue;

                    double cost = current.metres + g.CostLength(e);
                    if (best.TryGetValue(d, out double old))
                    {
                        if (cost >= old) continue;
                        queue.Remove((old, d));
                    }
                    previous[d] = incoming;
                    best[d] = cost;
                    queue.Add((cost, d));
                }
            }
            return false;
        }

        static bool Allowed(RouteGraph g, int e, bool destination, TrafficProfiles.Profile p,
            Func<int, bool> window)
        {
            byte flags = g.EdgeFlags[e];
            if ((flags & RouteGraph.FlagRestricted) != 0) return false;
            bool noTruck = (flags & RouteGraph.FlagNoTruck) != 0 ||
                (!destination && (flags & RouteGraph.FlagHgvDestination) != 0);
            bool open = p.Type != TrafficProfiles.Kind.Truck ||
                (flags & RouteGraph.FlagHgvTimed) == 0 || window?.Invoke(e) == true;
            return p.CanEnter(Limit(g.EdgeMaxLengthCm, e, .01f), float.PositiveInfinity,
                Limit(g.EdgeMaxHeightCm, e, .01f), Limit(g.EdgeMaxWeightC, e, 10f),
                Limit(g.EdgeMaxAxleLoadC, e, 10f), noTruck, open);
        }

        // Older graphs and synthetic tiles may omit entire limit columns.
        static float Limit(ushort[] column, int edge, float scale) =>
            edge >= column.Length || column[edge] == 0 ? float.PositiveInfinity : column[edge] * scale;
    }
}
