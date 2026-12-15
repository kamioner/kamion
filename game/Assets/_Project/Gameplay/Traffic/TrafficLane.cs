using Game.Core.Navigation;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    public readonly struct TrafficLane
    {
        // At the requested station. Width excludes shoulders and is centred on the
        // graph polyline. SurfaceY is the scene height at the lane centre.
        public readonly struct Section
        {
            public readonly float Width, SurfaceY;

            public Section(float width, float surfaceY)
            {
                Width = width;
                SurfaceY = surfaceY;
            }
        }

        public readonly Vector3 Point, Tangent;
        public readonly byte Mask;
        public readonly int Count;

        TrafficLane(Vector3 point, Vector3 tangent, byte mask, int count)
        {
            Point = point;
            Tangent = tangent;
            Mask = mask;
            Count = count;
        }

        // s starts at the entry node. Lane zero is leftmost in travel order.
        public static bool TrySample(RouteGraph graph, int directed, int lane, float s,
            Section section, out TrafficLane sample)
        {
            sample = default;
            int edge = directed >> 1;
            bool reverse = (directed & 1) != 0;
            if (graph == null || directed < 0 || edge >= graph.EdgeCount ||
                !(section.Width > 0) || !float.IsFinite(section.Width) ||
                !float.IsFinite(section.SurfaceY)) return false;

            bool oneWay = graph.IsOneway(edge);
            if (reverse && oneWay) return false;

            // A confirmed section with no lane tags supports one track per legal
            // direction. Count stays one so there is no adjacent passing lane.
            int tagged = graph.LaneCount(edge, reverse);
            int count = Mathf.Max(1, tagged);
            int opposing = oneWay ? 0 : Mathf.Max(1, graph.LaneCount(edge, !reverse));
            if (lane < 0 || lane >= count) return false;

            float length = graph.GeomLength(edge);
            if (!(length > 0 && s >= 0 && s <= length) || !float.IsFinite(length)) return false;

            float station = reverse ? length - s : s;
            int first = graph.EdgeStart[edge], last = graph.EdgeStart[edge + 1] - 1;
            // At a vertex use the outgoing segment, except at the exit.
            for (int i = reverse ? last : first; reverse ? i > first : i < last; i += reverse ? -1 : 1)
            {
                int j = reverse ? i - 1 : i + 1;
                float a = graph.PointS[i], b = graph.PointS[j];
                if (a == b || (reverse ? station < b : station > b)) continue;
                if (station == b && s < length) continue;

                Vector2 axis = Vector2.Lerp(graph.Points[i], graph.Points[j], (station - a) / (b - a));
                Vector2 dir = (graph.Points[j] - graph.Points[i]).normalized;
                if (dir == Vector2.zero) return false;
                float width = section.Width / (count + opposing);
                float right = section.Width * 0.5f - (count - lane - 0.5f) * width;
                Vector3 point = new Vector3(axis.x + dir.y * right, section.SurfaceY, axis.y - dir.x * right);
                byte mask = tagged == 0 ? (byte)0 : graph.LaneMask(edge, reverse, lane);
                sample = new TrafficLane(point, new Vector3(dir.x, 0, dir.y), mask, count);
                return true;
            }
            return false;
        }
    }
}
