using Game.Core.Navigation;
using UnityEngine;
using Body = Game.Gameplay.Traffic.TrafficProfiles.Body;

namespace Game.Gameplay.Traffic
{
    // Build once per scene/profile, after route access checks. Coordinates are local XZ.
    public sealed class TrafficConnector
    {
        public readonly struct Port
        {
            public readonly int Directed, Lane;
            public readonly int? Level;
            public readonly TrafficLane.Section Section;

            public Port(int directed, int lane, int? level, TrafficLane.Section section)
            {
                Directed = directed;
                Lane = lane;
                Level = level;
                Section = section;
            }

            internal bool Sample(RouteGraph graph, bool entering, float setback, float width,
                out TrafficLane pose)
            {
                pose = default;
                int edge = Directed >> 1;
                if (Directed < 0 || edge >= graph.EdgeCount) return false;
                float s = entering ? graph.GeomLength(edge) - setback : setback;
                if (!TrafficLane.TrySample(graph, Directed, Lane, s, Section, out pose)) return false;
                int opposite = graph.IsOneway(edge) ? 0 :
                    Mathf.Max(1, graph.LaneCount(edge, (Directed & 1) == 0));
                return width <= Section.Width / (pose.Count + opposite);
            }
        }

        public readonly Port From, To;
        public readonly byte Turn;
        readonly Body[] sweep;

        TrafficConnector(Port from, Port to, byte turn, Body[] sweep)
        {
            From = from;
            To = to;
            Turn = turn;
            this.sweep = sweep;
        }

        // Setback is the distance from the node to each boundary of the junction.
        // The scene supplies the confirmed level and available space for both bodies.
        public static bool TryCreate(RouteGraph graph, Port from, Port to, float setback,
            TrafficProfiles.Profile profile, Rect clearance, out TrafficConnector connector)
        {
            connector = null;
            if (graph == null || !profile.Valid || !(setback > 0) || !from.Level.HasValue ||
                from.Level != to.Level || (from.Directed >> 1) == (to.Directed >> 1) ||
                !from.Sample(graph, true, setback, profile.Width, out var a) ||
                !to.Sample(graph, false, setback, profile.Width, out var b)) return false;

            int via = graph.EndNode(from.Directed);
            if (graph.StartNode(to.Directed) != via ||
                !graph.TurnAllowed(from.Directed >> 1, via, to.Directed >> 1)) return false;
            byte turn = LaneGuidance.ClassBit(Vector3.SignedAngle(a.Tangent, b.Tangent, Vector3.up));
            if (turn == RouteGraph.LaneReverse || (a.Mask != 0 && (a.Mask & turn) == 0)) return false;

            Vector2 start = XZ(a.Point), end = XZ(b.Point);
            Vector2 incoming = XZ(a.Tangent), outgoing = XZ(b.Tangent);
            // Cubic Bezier with endpoint tangents. WORKING_VALUE for synthetic junctions.
            float handle = setback * .55f;
            Vector2 p = start + handle * incoming, q = end - handle * outgoing;
            const float spacing = .25f; // WORKING_VALUE metres, bound via maximum derivative
            int steps = Mathf.CeilToInt(3 * Mathf.Max(handle, (q - p).magnitude) / spacing);
            bool trailer = profile.Type == TrafficProfiles.Kind.Truck;
            var bodies = new Body[(steps + 1) * (trailer ? 2 : 1)];
            var outline = new TrafficProfiles.Outline(profile, start, incoming);
            int count = 0;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Vector2 u = Vector2.Lerp(start, p, t), v = Vector2.Lerp(p, q, t), w = Vector2.Lerp(q, end, t);
                Vector2 left = Vector2.Lerp(u, v, t), right = Vector2.Lerp(v, w, t);
                if (left == right) return false;
                outline.Sample(Vector2.Lerp(left, right, t), right - left);
                if (!Fits(clearance, outline.Lead) || (trailer && !Fits(clearance, outline.Tail))) return false;
                bodies[count++] = outline.Lead;
                if (trailer) bodies[count++] = outline.Tail;
            }
            connector = new TrafficConnector(from, to, turn, bodies);
            return true;
        }

        static Vector2 XZ(Vector3 point) => new Vector2(point.x, point.z);

        static bool Fits(Rect area, Body body)
        {
            Vector2 min = Vector2.Min(body.Front, body.Rear) - area.min;
            Vector2 max = area.max - Vector2.Max(body.Front, body.Rear);
            return Mathf.Min(min.x, max.x) >= Mathf.Abs(body.HalfWidth.x) &&
                   Mathf.Min(min.y, max.y) >= Mathf.Abs(body.HalfWidth.y);
        }

        // Compare all stations independently of arrival time. Cache pairs at graph setup.
        public bool ConflictsWith(TrafficConnector other)
        {
            if (From.Level != other.From.Level) return false;
            foreach (var a in sweep)
                foreach (var b in other.sweep)
                    if (!Separated(a, b, a.HalfWidth) && !Separated(a, b, a.Front - a.Rear) &&
                        !Separated(a, b, b.HalfWidth) && !Separated(a, b, b.Front - b.Rear)) return true;
            return false;
        }

        // Separating axis test, using doubled centres and radii. Contact counts as conflict.
        static bool Separated(Body a, Body b, Vector2 axis)
        {
            float Radius(Body body) => Mathf.Abs(Vector2.Dot(body.Front - body.Rear, axis)) +
                                       2 * Mathf.Abs(Vector2.Dot(body.HalfWidth, axis));
            return Mathf.Abs(Vector2.Dot((a.Front - b.Front) + (a.Rear - b.Rear), axis)) >
                   Radius(a) + Radius(b);
        }
    }
}
