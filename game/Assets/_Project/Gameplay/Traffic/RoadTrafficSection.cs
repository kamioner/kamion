using System;
using System.Collections.Generic;
using Game.Core.Navigation;
using UnityEngine;

namespace Game.Gameplay.Traffic
{
    /// <summary>
    /// One carriageway between two junctions, in the driving direction, in absolute metres (EPSG:2180, double), so tile
    /// seams and origin shifts do not exist here. Built once from the routing graphs; queries allocate nothing.
    /// Lateral offsets: + = right of the driving direction.
    /// </summary>
    public sealed class RoadTrafficSection
    {
        // WORKING_VALUE: comfortable cornering and slowing down before a slower stretch.
        const float LateralAccel = 2f, ProfileBraking = 1.5f, MinSpeed = 5f;

        public readonly string Route;
        public readonly double[] X, Y;
        public readonly float[] S;
        /// <summary>Free speed at each vertex [m/s] (limit, bends, slowing ahead) and the time to reach it from 0.</summary>
        public readonly float[] Speed, Time;
        /// <summary>Lane centres, left to right.</summary>
        public readonly float[] Lanes;
        /// <summary>Distance along the whole route of s = 0 (diagnostics).</summary>
        public readonly float RouteS;
        public float Length => S[S.Length - 1];
        public float LeftLane => Lanes[0];
        public float RightLane => Lanes[Lanes.Length - 1];

        internal RoadTrafficSection(string route, List<double> x, List<double> y, List<float> limit, float[] lanes, float routeS)
        {
            Route = route; X = x.ToArray(); Y = y.ToArray(); Lanes = lanes; RouteS = routeS;
            int n = X.Length;
            S = new float[n]; Speed = new float[n]; Time = new float[n];
            for (int i = 1; i < n; i++) S[i] = S[i - 1] + (float)Dist(i - 1, i);
            for (int i = 0; i < n; i++)
            {
                float v = limit[i];
                if (i > 0 && i + 1 < n)
                {
                    double a = Dist(i - 1, i), b = Dist(i, i + 1), c = Dist(i - 1, i + 1);
                    double cross = Math.Abs((X[i] - X[i - 1]) * (Y[i + 1] - Y[i]) - (Y[i] - Y[i - 1]) * (X[i + 1] - X[i]));
                    if (cross > 1e-6) v = Mathf.Min(v, Mathf.Sqrt(LateralAccel * (float)(a * b * c / (2 * cross))));
                }
                Speed[i] = Mathf.Max(MinSpeed, v);
            }
            for (int i = n - 2; i >= 0; i--)
                Speed[i] = Mathf.Min(Speed[i], Mathf.Sqrt(Speed[i + 1] * Speed[i + 1] + 2f * ProfileBraking * (S[i + 1] - S[i])));
            for (int i = 1; i < n; i++) Time[i] = Time[i - 1] + 2f * (S[i] - S[i - 1]) / (Speed[i] + Speed[i - 1]);
        }

        double Dist(int a, int b) => Math.Sqrt((X[b] - X[a]) * (X[b] - X[a]) + (Y[b] - Y[a]) * (Y[b] - Y[a]));

        int Segment(float s, int hint)
        {
            int i = hint < 0 ? 0 : hint > S.Length - 2 ? S.Length - 2 : hint;
            while (i > 0 && s < S[i]) i--;
            while (i < S.Length - 2 && s >= S[i + 1]) i++;
            return i;
        }

        /// <summary>Point at station s and lateral offset; outside [0, Length] the end segments are extended.</summary>
        public void Point(float s, float lateral, ref int hint, out double x, out double y, out float dx, out float dy)
        {
            int i = hint = Segment(s, hint);
            float len = S[i + 1] - S[i];
            dx = (float)(X[i + 1] - X[i]) / len; dy = (float)(Y[i + 1] - Y[i]) / len;
            double t = s - S[i];
            x = X[i] + dx * t + dy * lateral;
            y = Y[i] + dy * t - dx * lateral;
        }

        /// <summary>Free speed at s [m/s].</summary>
        public float SpeedAt(float s, ref int hint)
        {
            int i = hint = Segment(s, hint);
            return Mathf.Lerp(Speed[i], Speed[i + 1], (s - S[i]) / (S[i + 1] - S[i]));
        }

        /// <summary>Seconds from 0 to s at free speed.</summary>
        public float TimeAt(float s, ref int hint)
        {
            int i = hint = Segment(s, hint);
            return Mathf.Lerp(Time[i], Time[i + 1], (s - S[i]) / (S[i + 1] - S[i]));
        }

        /// <summary>Nearest station and lateral offset of a point (whole line). Ends are extended straight.</summary>
        public void Project(double x, double y, out float s, out float lateral, out int segment) =>
            Project(x, y, 0, S.Length - 2, out s, out lateral, out segment);

        /// <summary>As <see cref="Project(double,double,out float,out float,out int)"/>, only near a known segment.</summary>
        public void ProjectNear(double x, double y, int near, out float s, out float lateral) =>
            Project(x, y, Math.Max(0, near - 4), Math.Min(S.Length - 2, near + 4), out s, out lateral, out _);

        void Project(double x, double y, int first, int last, out float s, out float lateral, out int segment)
        {
            double best = double.MaxValue; s = lateral = 0f; segment = first;
            for (int i = first; i <= last; i++)
            {
                double len = S[i + 1] - S[i], dx = (X[i + 1] - X[i]) / len, dy = (Y[i + 1] - Y[i]) / len;
                double px = x - X[i], py = y - Y[i];
                double t = px * dx + py * dy;
                if (t < 0 && i > 0) t = 0; else if (t > len && i < S.Length - 2) t = len;
                double ex = px - dx * t, ey = py - dy * t, d = ex * ex + ey * ey;
                if (d >= best) continue;
                best = d; segment = i; s = S[i] + (float)t;
                lateral = (float)(Math.Sqrt(d) * (dy * ex - dx * ey >= 0 ? 1 : -1));
            }
        }

        // ------------------------------------------------------------------ building (once, allocates)

        /// <summary>One tile of a planned route: its graph, the directed edges in order and the tile origin.</summary>
        public readonly struct Piece
        {
            public readonly RouteGraph Graph; public readonly int[] Directed; public readonly int Count;
            public readonly double AnchorX, AnchorY;
            public Piece(RouteGraph graph, int[] directed, int count, double anchorX, double anchorY)
            { Graph = graph; Directed = directed; Count = count; AnchorX = anchorX; AnchorY = anchorY; }
        }

        /// <summary>
        /// Cuts a planned route into junction-free sections. A section ends at every node where any other road of the
        /// graph joins, at roundabouts, at links and where the cross-section is not the plain one (extra turning lane).
        /// </summary>
        public static void Build(string route, IReadOnlyList<Piece> pieces, RoadTrafficConfig config, float lastM, float firstM,
            List<RoadTrafficSection> output)
        {
            double total = 0;
            foreach (var p in pieces) for (int k = 0; k < p.Count; k++) total += p.Graph.GeomLength(p.Directed[k] >> 1);
            var x = new List<double>(); var y = new List<double>(); var limit = new List<float>();
            float[] lanes = null;
            double s = 0, start = 0;

            void Close()
            {
                if (x.Count > 1 && lanes != null) Add(route, x, y, limit, lanes, (float)start, (float)total, config, lastM, firstM, output);
                x.Clear(); y.Clear(); limit.Clear(); lanes = null;
            }

            for (int pi = 0; pi < pieces.Count; pi++)
            {
                var p = pieces[pi]; var g = p.Graph;
                var degree = new int[g.NodeCount];
                for (int e = 0; e < g.EdgeCount; e++) { degree[g.EdgeFrom[e]]++; degree[g.EdgeTo[e]]++; }
                for (int k = 0; k < p.Count; k++)
                {
                    int d = p.Directed[k], e = d >> 1;
                    bool reverse = (d & 1) != 0;
                    float[] section = Lanes2(g, e, reverse, config.laneWidthM);
                    bool plain = section != null && (g.EdgeFlags[e] & (RouteGraph.FlagRoundabout | RouteGraph.FlagLink)) == 0;
                    if (!plain || lanes != null && (lanes.Length != section.Length || lanes[0] != section[0])) Close();
                    if (plain)
                    {
                        if (x.Count == 0) start = s;
                        lanes = section;
                        Append(p, d, config, x, y, limit);
                    }
                    s += g.GeomLength(e);
                    // A seam node has one edge in each of the two tiles; inside a tile a plain joint has exactly two.
                    bool seam = k == p.Count - 1 && pi + 1 < pieces.Count;
                    if (degree[g.EndNode(d)] > (seam ? 1 : 2)) Close();
                }
            }
            Close();
        }

        static void Append(in Piece p, int directed, RoadTrafficConfig config, List<double> x, List<double> y, List<float> limit)
        {
            var g = p.Graph;
            int e = directed >> 1, kmh = g.SpeedLimit(directed), a = g.EdgeStart[e], b = g.EdgeStart[e + 1] - 1;
            bool reverse = (directed & 1) != 0;
            float v = (kmh > 0 ? kmh : config.defaultLimitKmh) / 3.6f;
            for (int i = reverse ? b : a; reverse ? i >= a : i <= b; i += reverse ? -1 : 1)
            {
                double px = p.AnchorX + g.Points[i].x, py = p.AnchorY + g.Points[i].y;
                int n = x.Count;
                if (n > 0 && Math.Abs(x[n - 1] - px) + Math.Abs(y[n - 1] - py) < 0.05)
                { limit[n - 1] = Mathf.Min(limit[n - 1], v); continue; }
                x.Add(px); y.Add(py); limit.Add(v);
            }
        }

        internal static RoadTrafficSection Whole(string route, IReadOnlyList<Piece> pieces, RoadTrafficConfig config)
        {
            var x = new List<double>(); var y = new List<double>(); var limit = new List<float>();
            foreach (var p in pieces) for (int k = 0; k < p.Count; k++) Append(p, p.Directed[k], config, x, y, limit);
            return new RoadTrafficSection(route, x, y, limit, new[] { -config.laneWidthM / 2, config.laneWidthM / 2 }, 0f);
        }

        // Dual carriageway: two lanes centred on the graph line. Two-way road: one lane each way. Anything else is not plain.
        static float[] Lanes2(RouteGraph g, int edge, bool reverse, float width)
        {
            int tagged = g.LaneCount(edge, reverse);
            if (g.IsOneway(edge)) return tagged == 0 || tagged == 2 ? new[] { -width / 2, width / 2 } : null;
            return tagged <= 1 && g.LaneCount(edge, !reverse) <= 1 ? new[] { width / 2 } : null;
        }

        static void Add(string route, List<double> x, List<double> y, List<float> limit, float[] lanes, float start, float total,
            RoadTrafficConfig c, float lastM, float firstM, List<RoadTrafficSection> output)
        {
            var whole = new RoadTrafficSection(route, x, y, limit, lanes, start);
            float a = c.junctionMarginM, b = whole.Length - c.junctionMarginM;
            if (b - a < c.minSectionM) return;
            if (lastM > 0f && start + a < total - lastM || firstM > 0f && start + b > firstM) return;
            var cx = new List<double>(); var cy = new List<double>(); var cl = new List<float>();
            int hint = 0;
            void Cut(float s)
            {
                whole.Point(s, 0f, ref hint, out double px, out double py, out _, out _);
                cx.Add(px); cy.Add(py); cl.Add(limit[hint]);
            }
            Cut(a);
            for (int i = 0; i < whole.S.Length; i++)
                if (whole.S[i] > a + 0.5f && whole.S[i] < b - 0.5f) { cx.Add(x[i]); cy.Add(y[i]); cl.Add(limit[i]); }
            Cut(b);
            output.Add(new RoadTrafficSection(route, cx, cy, cl, lanes, start + a));
        }
    }
}
