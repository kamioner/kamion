using Game.Core.Navigation;
using static Game.Gameplay.Traffic.TrafficPriority;

namespace Game.Gameplay.Traffic
{
    // One yield-controlled roundabout. The scene registers all legal connectors
    // with the same conflict table and supplies one snapshot per tick.
    public sealed class TrafficCircle
    {
        public readonly struct Option
        {
            public readonly Approach Head;
            // Minimum predicted rear clearance after the required safety margin
            // over the whole merge. FreeExit covers the space ahead.
            public readonly float RearMargin;

            public Option(Approach head, float rearMargin)
            {
                Head = head;
                RearMargin = rearMargin;
            }
        }

        readonly RouteGraph graph;
        readonly TrafficPriority priority;

        public TrafficCircle(RouteGraph graph, TrafficConflict zones, int capacity)
        {
            this.graph = graph;
            priority = new TrafficPriority(zones, capacity);
        }

        bool Ring(int directed) =>
            (graph.EdgeFlags[directed >> 1] & RouteGraph.FlagRoundabout) != 0;

        // Candidates are profile-approved paths at this node, in route preference
        // order. At entry choose before committing to an approach lane. On the
        // ring pass only the current lane and request exits from the target on.
        public Approach Choose(int directed, int lane, bool seekExit, Option[] options)
        {
            bool circulating = Ring(directed);
            Approach continuation = null;
            foreach (var option in options)
            {
                var head = option.Head;
                var claim = head.Claim;
                var path = claim.Path;
                if (path == null || path.From.Directed != directed || !head.SignalAllows ||
                    !(option.RearMargin >= 0) || !(claim.FreeExit >= claim.Length)) continue;

                if (!circulating)
                {
                    if (head.Control == Sign.Yield && Ring(path.To.Directed)) return head;
                    continue;
                }

                if (head.Control != Sign.Main || path.From.Lane != lane) continue;
                if (Ring(path.To.Directed))
                {
                    if (path.To.Lane == lane && continuation == null) continuation = head;
                    continue;
                }

                // No diagonal exit across a neighbouring lane, even if the
                // downstream road has space. A missed exit leaves seekExit set.
                int count = graph.LaneCount(directed >> 1, (directed & 1) != 0);
                if (seekExit && lane == System.Math.Max(1, count) - 1) return head;
            }
            return continuation;
        }

        // Submit only selected heads together. A selection is not permission
        // to move until Granted. The session releases the zone after tail passage.
        public void Resolve(params Approach[] selected) => priority.Resolve(selected);
    }
}
