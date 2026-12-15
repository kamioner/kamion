using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace TileLab
{
    // One directed, junction-trimmed chain. Include the same end frames on both tiles.
    // Metres, E/U/N. The profile decoder supplies the right miter (not normalized),
    // signed outward grades (negative = downhill) and continuous chainage.
    public static class RoadJobs
    {
        public struct Side
        {
            public float halfWidth, laneWidth, grade;
            public float paved, pavedGrade, gravel, gravelGrade;
            public float depth, bankRunPerRise, bottom;
        }

        public struct Station
        {
            public Vector3 axis;
            public Vector2 right;
            public float distance;
            public Side left, rightSide;
        }

        public struct Vertex
        {
            public Vector3 position;
            public Vector2 uv, wear;
        }

        // Left rim to right rim, shared crown. Strip materials from the centre out:
        // carriageway, paved shoulder, gravel, grass x3. Skip collapsed triangles.
        public const int Crown = 6;
        public const int Columns = 2 * Crown + 1;

        // Rural section from worldgen/roads/network.py side_profile. The outer
        // bank returns to gutter elevation. A zero depth disables the ditch.
        public static Vertex Sample(Station s, int column)
        {
            int offset = column - Crown;
            int k = offset < 0 ? -offset : offset;
            Side p = offset < 0 ? s.left : s.rightSide;
            float x = k == 0 ? 0 : p.halfWidth;
            float y = x * p.grade;
            if (k >= 2)
            {
                x += p.paved;
                y += p.paved * p.pavedGrade;
            }
            if (k >= 3)
            {
                x += p.gravel;
                y += p.gravel * p.gravelGrade;
            }
            if (k >= 4 && p.depth > 0)
            {
                x += p.depth * p.bankRunPerRise;
                y -= p.depth;
                if (k >= 5) x += p.bottom;
                if (k == 6)
                {
                    float rim = p.halfWidth * p.grade;
                    x += Mathf.Max(0, rim - y) * p.bankRunPerRise;
                    y = rim;
                }
            }
            float lateral = offset < 0 ? -x : x;
            return new Vertex
            {
                position = s.axis + new Vector3(s.right.x * lateral, y, s.right.y * lateral),
                uv = new Vector2(lateral, s.distance),
                wear = new Vector2(x / p.laneWidth, p.halfWidth - x)
            };
        }

        [BurstCompile(FloatMode = FloatMode.Strict)]
        public struct Build : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Station> stations;
            [WriteOnly] public NativeArray<Vertex> vertices;

            // Schedule stations.Length * Columns iterations.
            public void Execute(int i) => vertices[i] = Sample(stations[i / Columns], i % Columns);
        }

        public struct Triangle
        {
            public Vector3 a, b, c;
            public Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                this.a = a;
                this.b = b;
                this.c = c;
            }
        }

        static float Area(Vector3 a, Vector3 b, Vector3 p) =>
            (b.z - a.z) * (p.x - a.x) - (b.x - a.x) * (p.z - a.z);

        // Allocate (stations.Length - 1) * (Columns - 1) * 6 indices.
        // Fixed slots keep material ranges deterministic. A collapsed or inverted
        // face is encoded as a degenerate triple for compaction before publication.
        [BurstCompile(FloatMode = FloatMode.Strict)]
        public struct Triangulate : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Vertex> vertices;
            [WriteOnly, NativeDisableParallelForRestriction] public NativeArray<int> indices;

            public void Execute(int strip)
            {
                int a = strip + strip / (Columns - 1);
                int b = a + Columns;
                Face(strip * 6, a, b, b + 1);
                Face(strip * 6 + 3, a, b + 1, a + 1);
            }

            void Face(int i, int a, int b, int c)
            {
                if (Area(vertices[a].position, vertices[b].position, vertices[c].position) <= 0)
                    b = c = a;
                indices[i] = a;
                indices[i + 1] = b;
                indices[i + 2] = c;
            }
        }

        // Subtract a convex ground-level segment, including both ditches.
        // Clockwise in E/N. Bridge spans must be excluded by the graph adapter.
        public struct Footprint
        {
            public Vector3 left0, left1, right1, right0;

            public static Footprint From(NativeArray<Vertex> vertices, int segment)
            {
                int i = segment * Columns;
                return new Footprint
                {
                    left0 = vertices[i].position,
                    left1 = vertices[i + Columns].position,
                    right1 = vertices[i + 2 * Columns - 1].position,
                    right0 = vertices[i + Columns - 1].position
                };
            }

            // Reject folded profiles before using either mesh, e.g. on tight bends.
            public bool Valid =>
                Area(left0, left1, right1) > 0 && Area(left1, right1, right0) > 0 &&
                Area(right1, right0, left0) > 0 && Area(right0, left0, left1) > 0;

            bool Outside(Vector3 a, Vector3 b) =>
                Area(a, b, left0) <= 0 && Area(a, b, left1) <= 0 &&
                Area(a, b, right0) <= 0 && Area(a, b, right1) <= 0;

            static bool Outside(Triangle t, Vector3 a, Vector3 b) =>
                Area(a, b, t.a) <= 0 && Area(a, b, t.b) <= 0 && Area(a, b, t.c) <= 0;

            // Upward-wound terrain. A separating axis avoids fragmenting near misses.
            bool Overlaps(Triangle t) =>
                !Outside(t.a, t.b) && !Outside(t.b, t.c) && !Outside(t.c, t.a) &&
                !Outside(t, left0, left1) && !Outside(t, left1, right1) &&
                !Outside(t, right1, right0) && !Outside(t, right0, left0);

            // A cut on a shared station can round a few float ULPs beyond
            // the next segment. Classify that narrow band as inside both caps
            // so that no terrain slivers survive beneath the carriageway.
            static float DistanceSign(Vector3 a, Vector3 b, Vector3 p, float tolerance)
            {
                float area = Area(a, b, p);
                return area < 0 && area >= -tolerance ? 0 : area;
            }

            // Only the inside polygon advances to the next half-plane. A triangle
            // clipped by four lines has at most seven corners.
            static void Split(ref FixedList128Bytes<Vector3> poly, Vector3 a, Vector3 b,
                NativeList<Triangle> output, bool cap = false)
            {
                if (poly.Length < 3) return;
                FixedList128Bytes<Vector3> inside = default, outside = default;
                bool hasOutside = false;
                Vector3 p = poly[poly.Length - 1];
                float tolerance = cap ? 0.0002f * (Mathf.Abs(b.x - a.x) + Mathf.Abs(b.z - a.z)) : 0; // WORKING_VALUE, m
                float dp = DistanceSign(a, b, p, tolerance);
                for (int i = 0; i < poly.Length; i++)
                {
                    Vector3 q = poly[i];
                    float dq = DistanceSign(a, b, q, tolerance);
                    if ((dp < 0 && dq > 0) || (dp > 0 && dq < 0))
                    {
                        // Same operation order on both sides of a shared terrain edge.
                        Vector3 hit = dp < 0 ? p + (q - p) * (dp / (dp - dq))
                                            : q + (p - q) * (dq / (dq - dp));
                        inside.Add(hit);
                        outside.Add(hit);
                    }
                    if (dq < 0) hasOutside = true;
                    if (dq >= 0) inside.Add(q);
                    if (dq <= 0) outside.Add(q);
                    p = q;
                    dp = dq;
                }
                for (int i = 2; hasOutside && i < outside.Length; i++)
                    if (Area(outside[0], outside[i - 1], outside[i]) > 0)
                        output.Add(new Triangle(outside[0], outside[i - 1], outside[i]));
                poly = inside;
            }

            public void Subtract(Triangle t, NativeList<Triangle> output)
            {
                if (!Overlaps(t))
                {
                    output.Add(t);
                    return;
                }
                FixedList128Bytes<Vector3> poly = default;
                poly.Add(t.a);
                poly.Add(t.b);
                poly.Add(t.c);
                // Bound the longitudinal interval first. Otherwise a side cut can
                // extend past a station and leave a terrain edge spanning two rims.
                Split(ref poly, left1, right1, output, true);
                Split(ref poly, right0, left0, output, true);
                Split(ref poly, left0, left1, output);
                Split(ref poly, right1, right0, output);
            }

            static bool OnRim(Vector3 p, Vector3 a, Vector3 b, out Vector3 hit)
            {
                // WORKING_VALUE: 1 mm tolerance for float intersections in tile space.
                const float epsilon = 0.001f;
                Vector3 d = b - a;
                float length2 = d.x * d.x + d.z * d.z;
                hit = p;
                if (length2 == 0) return false;
                float u = Mathf.Clamp01(((p.x - a.x) * d.x + (p.z - a.z) * d.z) / length2);
                Vector3 q = a + d * u;
                float x = q.x - p.x, z = q.z - p.z;
                hit.y = q.y;
                return x * x + z * z <= epsilon * epsilon;
            }

            // Preserve the original terrain plane even at newly introduced T vertices.
            // Close each exposed edge to the bank with a grass flange (side_profile).
            // Orient each half toward the lower surface, including a change of sign.
            static void Flange(Vector3 p, Vector3 q, Vector3 a, Vector3 b, NativeList<Triangle> output)
            {
                if (!OnRim(p, a, b, out var u) || !OnRim(q, a, b, out var v)) return;
                float h = u.y - p.y, k = v.y - q.y;
                if ((h < 0 && k > 0) || (h > 0 && k < 0))
                {
                    Vector3 middle = p + (q - p) * (h / (h - k));
                    output.Add(new Triangle(middle, p, u));
                    output.Add(new Triangle(q, middle, v));
                    return;
                }
                if (h != 0) output.Add(new Triangle(q, p, u));
                if (k != 0) output.Add(new Triangle(q, u, v));
            }

            public void JoinRims(Vector3 p, Vector3 q, NativeList<Triangle> output)
            {
                Flange(p, q, left0, left1, output);
                Flange(p, q, right0, right1, output);
            }
        }
        // One job per terrain batch in the road corridor. CSR offsets delimit the
        // spatially filtered, ID-sorted candidate list for each source triangle.
        // Include touching segments for rim joins. Caller owns both reusable lists.
        [BurstCompile(FloatMode = FloatMode.Strict)]
        public struct CutTerrain : IJob
        {
            [ReadOnly] public NativeArray<Triangle> terrain;
            [ReadOnly] public NativeArray<Footprint> footprints;
            [ReadOnly] public NativeArray<int> offsets, candidates;
            public NativeList<Triangle> result, scratch, flanges;

            public void Execute()
            {
                result.Clear();
                flanges.Clear();
                for (int i = 0; i < terrain.Length; i++)
                {
                    int start = result.Length;
                    result.Add(terrain[i]);
                    int first = offsets[i], end = offsets[i + 1];
                    for (int j = first; j < end && result.Length > start; j++)
                    {
                        Footprint f = footprints[candidates[j]];
                        scratch.Clear();
                        for (int k = start; k < result.Length; k++)
                            f.Subtract(result[k], scratch);
                        result.ResizeUninitialized(start);
                        if (scratch.Length != 0) result.AddRange(scratch.AsArray());
                    }
                    // Join exposed edges only after all cuts, never on a plane extension.
                    for (int k = start; k < result.Length; k++)
                    {
                        Triangle t = result[k];
                        for (int j = first; j < end; j++)
                        {
                            Footprint f = footprints[candidates[j]];
                            f.JoinRims(t.a, t.b, flanges);
                            f.JoinRims(t.b, t.c, flanges);
                            f.JoinRims(t.c, t.a, flanges);
                        }
                    }
                }
            }
        }
    }
}
