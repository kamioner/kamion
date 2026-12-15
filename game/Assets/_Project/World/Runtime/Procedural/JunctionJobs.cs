using System;
using Unity.Collections;
using Unity.Jobs;
using Unity.Burst;

namespace TileLab
{
    // One job per junction. Replace the road strips inside its perimeter.
    // Supply closed, noded contours (split every intersection before packing).
    // Even/odd within each material, highest material slot wins across materials.
    // Run paint separately as decals, without adding it to the collision mesh.
    [BurstCompile]
    public struct JunctionJobs : IJob
    {
        public struct Point
        {
            public int E, U, N; // tile-local centimetres, including decoded KTL exceptions
        }

        public struct Edge
        {
            public Point A, B;
            public int Material; // local slot 0..31
        }

        public struct Triangle
        {
            public Point A, B, C;
            public int Material;
        }

        public struct Crossing
        {
            public Point Low, High;
            public int Material;
        }

        [ReadOnly] public NativeArray<Edge> Edges;
        public NativeArray<Crossing> Scratch; // Edges.Length
        public NativeList<Triangle> Output;
        public NativeArray<int> Status; // one element, zero on success

        public const int InvalidInput = 1, UnsplitIntersection = 2, OpenContour = 3;

        public void Execute()
        {
            Output.Clear();
            int error = Sweep();
            if (error != 0) Output.Clear();
            Status[0] = error;
        }

        int Sweep()
        {
            if (Scratch.Length < Edges.Length) return InvalidInput;
            int row = int.MaxValue;
            for (int i = 0; i < Edges.Length; i++)
            {
                Edge e = Edges[i];
                if ((uint)e.Material >= 32 || !Valid(e.A) || !Valid(e.B)) return InvalidInput;
                row = Math.Min(row, Math.Min(e.A.N, e.B.N));
            }

            while (true)
            {
                int next = int.MaxValue;
                for (int i = 0; i < Edges.Length; i++)
                {
                    Edge e = Edges[i];
                    if (e.A.N > row) next = Math.Min(next, e.A.N);
                    if (e.B.N > row) next = Math.Min(next, e.B.N);
                }
                if (next == int.MaxValue) return 0;

                int count = 0;
                for (int i = 0; i < Edges.Length; i++)
                {
                    Edge e = Edges[i];
                    Point a = e.A, b = e.B;
                    if (a.N > b.N) (a, b) = (b, a);
                    if (a.N > row || b.N < next) continue;
                    var c = new Crossing {
                        Low = At(a, b, row), High = At(a, b, next), Material = e.Material
                    };
                    int j = count++;
                    while (j > 0 && After(Scratch[j - 1], c))
                    {
                        Scratch[j] = Scratch[j - 1];
                        j--;
                    }
                    Scratch[j] = c;
                }

                uint mask = 0;
                for (int i = 0; i < count; i++)
                {
                    Crossing right = Scratch[i];
                    if (i > 0)
                    {
                        Crossing left = Scratch[i - 1];
                        if (left.High.E > right.High.E) return UnsplitIntersection;
                        if (mask != 0)
                        {
                            int slot = 0;
                            for (uint bits = mask; bits > 1; bits >>= 1) slot++;
                            Strip(left, right, slot);
                        }
                    }
                    mask ^= 1u << right.Material;
                }
                if (mask != 0) return OpenContour;
                row = next;
            }
        }

        // Bound products and differences for signed 64-bit interpolation.
        static bool Valid(Point p) =>
            Math.Abs((long)p.E) <= 1000000000 && Math.Abs((long)p.U) <= 1000000000 &&
            Math.Abs((long)p.N) <= 1000000000;

        static bool After(Crossing a, Crossing b) =>
            a.Low.E > b.Low.E || (a.Low.E == b.Low.E && a.High.E > b.High.E);

        static Point At(Point a, Point b, int n) => new Point {
            N = n,
            E = Lerp(a.E, b.E, n - a.N, b.N - a.N),
            U = Lerp(a.U, b.U, n - a.N, b.N - a.N)
        };

        static int Lerp(int a, int b, int t, int length)
        {
            long sum = (long)a * (length - t) + (long)b * t;
            long q = sum / length, twice = 2 * Math.Abs(sum % length);
            if (twice > length || (twice == length && (q & 1) != 0))
                q += sum < 0 ? -1 : 1;
            return (int)q;
        }

        // Keep all contour nodes on horizontal seams, including hole tips
        // and intermediate samples from a finer neighbouring strip.
        Point NextNode(Point start, Point end)
        {
            for (int i = 0; i < Edges.Length; i++)
            {
                Point p = Edges[i].A; // every node starts one directed edge
                if (p.N == start.N && p.E > start.E && p.E < end.E) end = p;
            }
            return end;
        }

        void Strip(Crossing left, Crossing right, int slot)
        {
            Point low = left.Low, high = left.High;
            while (low.E < right.Low.E || high.E < right.High.E)
            {
                Point a = NextNode(low, right.Low), b = NextNode(high, right.High);
                bool advanceLow = high.E == right.High.E ||
                    (low.E < right.Low.E && Math.Abs(a.E - high.E) <= Math.Abs(b.E - low.E));
                Output.Add(new Triangle { A = low, B = high, C = advanceLow ? a : b, Material = slot });
                if (advanceLow) low = a;
                else high = b;
            }
        }
    }
}
