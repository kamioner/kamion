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
    }
}
