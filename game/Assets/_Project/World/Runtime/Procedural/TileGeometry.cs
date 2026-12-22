using System.Collections.Generic;
using System.IO;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace TileLab
{
    // One contiguous vertex buffer. Match coarse boundary heights at fine patch edges.
    [BurstCompile]
    struct Heights : IJobParallelFor
    {
        [ReadOnly] public NativeArray<int> offsets;
        [ReadOnly] public NativeArray<int> steps;
        [ReadOnly] public NativeArray<ushort> samples;
        [NativeDisableParallelForRestriction] public NativeArray<Vector3> vertices;

        public void Execute(int patch)
        {
            int step = steps[patch], width = 64 / step + 1;
            int x = patch % 32, y = patch / 32;
            for (int j = 0; j < width; j++)
            for (int i = 0; i < width; i++)
            {
                int k = offsets[patch] + j * width + i;
                float h = samples[k];
                if (step == 2)
                {
                    bool vertical = (i == 0 && x > 0 && steps[patch-1] == 8) ||
                                    (i == 32 && x < 31 && steps[patch+1] == 8);
                    bool horizontal = (j == 0 && y > 0 && steps[patch-32] == 8) ||
                                      (j == 32 && y < 31 && steps[patch+32] == 8);
                    int r = vertical ? j % 4 : horizontal ? i % 4 : 0;
                    if (r != 0)
                    {
                        int stride = vertical ? width : 1;
                        h = (samples[k-r*stride]*(4-r) + samples[k+(4-r)*stride]*r)*0.25f;
                    }
                }
                vertices[k] = new Vector3(x*64+i*step-1024, h*0.01f, 1024-y*64-j*step);
            }
        }
    }

    sealed class Geometry
    {
        public readonly List<Vector3> points = new();
        public readonly List<Vector3> normals = new();
        public readonly List<Vector2> uvs = new();
        public readonly List<Color32> colors = new();
        public readonly List<int> indices = new();

        public sealed class RuralChain
        {
            public Vector3[] axis;
            public Vector3[] right;
            public float[] distance;
            public float halfWidth;
            public float gravelWidth;
            public int flags;
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int k = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            indices.Add(k); indices.Add(k+2); indices.Add(k+3);
        }

        // Smooth longitudinal ribbon strip with crisp cross-sectional edges.
        // Winding matches Quad(a_left, b_left, b_right, a_right) -> +Y normal.
        public void AddStrip(Vector3[] left, Vector3[] right, bool[] active,
            byte leftAo, byte rightAo, Vector2[] leftUv = null, Vector2[] rightUv = null,
            bool hasColors = false)
        {
            int n = left.Length;
            int[] li = new int[n];
            int[] ri = new int[n];
            for (int i = 0; i < n; i++) li[i] = ri[i] = -1;
            int start = points.Count;
            for (int i = 0; i < n - 1; i++)
            {
                if (!active[i]) continue;
                if (li[i] < 0)
                {
                    li[i] = points.Count;
                    points.Add(left[i]);
                    if (leftUv != null) uvs.Add(leftUv[i]);
                    if (hasColors) colors.Add(new Color32(0, 0, 100, leftAo));
                }
                if (ri[i] < 0)
                {
                    ri[i] = points.Count;
                    points.Add(right[i]);
                    if (rightUv != null) uvs.Add(rightUv[i]);
                    if (hasColors) colors.Add(new Color32(0, 0, 100, rightAo));
                }
                li[i + 1] = points.Count;
                points.Add(left[i + 1]);
                if (leftUv != null) uvs.Add(leftUv[i + 1]);
                if (hasColors) colors.Add(new Color32(0, 0, 100, leftAo));

                ri[i + 1] = points.Count;
                points.Add(right[i + 1]);
                if (rightUv != null) uvs.Add(rightUv[i + 1]);
                if (hasColors) colors.Add(new Color32(0, 0, 100, rightAo));

                indices.Add(li[i]); indices.Add(li[i + 1]); indices.Add(ri[i + 1]);
                indices.Add(li[i]); indices.Add(ri[i + 1]); indices.Add(ri[i]);
            }
        }

        public void House(BinaryReader input, Geometry roofs)
        {
            Vector3 p = Point(input);
            float w = input.ReadUInt16()*0.005f, d = input.ReadUInt16()*0.005f;
            float h = input.ReadUInt16()*0.01f;
            var rot = Quaternion.Euler(0, -input.ReadInt16()*0.005729578f, 0);
            float rise = input.ReadByte() == 1 ? Mathf.Min(h*0.4f, Mathf.Min(w,d)*0.7f) : 0;
            Vector3 x = rot*Vector3.right*w, z = rot*Vector3.forward*d;
            if (d > w) (x,z) = (z,-x);
            var e = p + Vector3.up*(h-rise);
            Vector3 a=e-x-z, b=e-x+z, c=e+x+z, f=e+x-z;
            Vector3 down = Vector3.down*(h-rise+1);
            Quad(b,a,a+down,b+down); Quad(c,b,b+down,c+down);
            Quad(f,c,c+down,f+down); Quad(a,f,f+down,a+down);
            var l = e-x+Vector3.up*rise;
            var r = e+x+Vector3.up*rise;
            roofs.Quad(a,l,r,f); roofs.Quad(l,b,c,r);
            if (rise > 0) { Quad(b,l,a,a); Quad(f,r,c,c); }
        }

        public static Vector3 Point(BinaryReader input)
        {
            float x = input.ReadUInt16()*0.04f-1024, z = input.ReadUInt16()*0.04f-1024;
            return new Vector3(x, input.ReadUInt16()*0.01f, z);
        }

        public void Junction(BinaryReader input, bool skirt=false)
        {
            var edges = new List<JunctionJobs.Edge>();
            var ringPoints = skirt ? new List<List<JunctionJobs.Point>>() : null;
            int rings = input.ReadUInt16();
            for (int r=0; r<rings; r++)
            {
                int count = input.ReadUInt16();
                if (count < 3) throw new InvalidDataException("Short contour");
                var pts = new List<JunctionJobs.Point>(count);
                for (int i=0; i<count; i++)
                {
                    pts.Add(new JunctionJobs.Point {
                        E=input.ReadInt32(), N=input.ReadInt32(), U=input.ReadUInt16() });
                }
                if (skirt)
                {
                    // Ensure exterior ring (r==0) is CCW and holes (r>0) are CW in E/N
                    // so outward wall normals point away from concrete with zero Z-fighting.
                    double area2 = 0;
                    for (int i=0; i<count; i++)
                    {
                        var p = pts[i];
                        var q = pts[(i+1)%count];
                        area2 += (double)p.E * q.N - (double)q.E * p.N;
                    }
                    if ((r==0 && area2 < 0) || (r>0 && area2 > 0)) pts.Reverse();
                    ringPoints.Add(pts);
                }
                for (int i=0; i<count; i++)
                    edges.Add(new JunctionJobs.Edge { A=pts[i], B=pts[(i+1)%count] });
            }
            Junction(edges,ringPoints);
        }

        public void Junction(List<JunctionJobs.Edge> edges, List<List<JunctionJobs.Point>> ringPoints=null, bool worker=false)
        {
            var allocator=worker ? Allocator.Persistent : Allocator.TempJob;
            bool skirt = ringPoints!=null;
            using var source = new NativeArray<JunctionJobs.Edge>(edges.ToArray(),allocator);
            using var scratch = new NativeArray<JunctionJobs.Crossing>(edges.Count,allocator);
            using var rows = new NativeArray<long>(edges.Count,allocator);
            using var triangles = new NativeList<JunctionJobs.Triangle>(allocator);
            using var status = new NativeArray<int>(1,allocator);
            var job=new JunctionJobs { Edges=source, Scratch=scratch, Rows=rows, Output=triangles, Status=status };
            if(worker) job.Execute();
            else job.Run();
            if (status[0]!=0 || triangles.Length==0)
                throw new InvalidDataException($"Junction contour {status[0]}");
            foreach (var t in triangles)
            {
                Add(t.A);
                Add(t.B);
                Add(t.C);
            }
            if (skirt)
            {
                // Single outward quad per edge with unshared vertices so RecalculateNormals()
                // produces crisp horizontal wall normals (never averaged to zero).
                foreach (var pts in ringPoints)
                {
                    int n = pts.Count;
                    for (int i=0; i<n; i++)
                    {
                        var va = Top(pts[i]);
                        var vb = Top(pts[(i+1)%n]);
                        var down = Vector3.down * .24f; // WORKING_VALUE
                        int k = points.Count;
                        points.Add(va); points.Add(vb);
                        points.Add(vb + down); points.Add(va + down);
                        indices.Add(k); indices.Add(k+1); indices.Add(k+2);
                        indices.Add(k); indices.Add(k+2); indices.Add(k+3);
                    }
                }
            }
            Vector3 Top(JunctionJobs.Point v) =>
                new Vector3(v.E*.01f-1024,v.U*.01f+.08f,v.N*.01f-1024);
            void Add(JunctionJobs.Point v)
            {
                indices.Add(points.Count);
                points.Add(Top(v));
            }
        }

        public void Road(BinaryReader input, Geometry gravel = null, Geometry paint = null, int profile = 0,
            List<RuralChain> ruralChains = null, List<Vector2[]> roadSegments = null)
        {
            float distance = (profile & 3)==1 ? input.ReadUInt16()*.01f : 0f;
            input.ReadUInt32(); // node pair
            float half = input.ReadUInt16()*0.005f;
            int count = input.ReadUInt16();
            if ((profile & 64) != 0 && (profile & 12) == 12 && count <= 2) { gravel = null; paint = null; }
            var raw = new Vector3[count];
            for (int i = 0; i < count; i++) raw[i] = Point(input) + Vector3.up * 0.08f;
            if (count < 2) return;

            var axis = new List<Vector3>(count);
            axis.Add(raw[0]);
            for (int i = 1; i < count; i++)
            {
                var d = raw[i] - axis[axis.Count - 1];
                if (d.x * d.x + d.z * d.z > 1e-6f) axis.Add(raw[i]);
            }
            int n = axis.Count;
            if (n < 2) return;

            if (roadSegments != null && (profile & 3) != 1)
            {
                for (int i = 0; i < n - 1; i++)
                    roadSegments.Add(new[] { new Vector2(axis[i].x, axis[i].z), new Vector2(axis[i + 1].x, axis[i + 1].z) });
            }

            var segN = new Vector3[n - 1];
            var dist = new float[n];
            dist[0] = distance;
            for (int i = 0; i < n - 1; i++)
            {
                var d = axis[i + 1] - axis[i];
                segN[i] = Vector3.Cross(Vector3.up, new Vector3(d.x, 0, d.z)).normalized;
                dist[i + 1] = dist[i] + Vector3.Distance(axis[i], axis[i + 1]);
            }

            // Unit miter right vectors; keep endpoints perpendicular to match junction cuts.
            var rights = new Vector3[n];
            rights[0] = segN[0];
            rights[n - 1] = segN[n - 2];
            for (int i = 1; i < n - 1; i++)
            {
                var bis = segN[i - 1] + segN[i];
                if (bis.sqrMagnitude < 1e-6f) rights[i] = segN[i];
                else
                {
                    bis.Normalize();
                    float denom = Mathf.Max(0.75f, Vector3.Dot(bis, segN[i]));
                    rights[i] = bis / denom;
                }
            }

            int kind = profile & 3;
            float gravelW = kind == 2 ? .75f : kind == 3 ? .50f : 1.00f; // WORKING_VALUE (xsec_rules.yaml g-single-ground: 1.00 m)
            float gravelGrade = kind == 3 ? -.10f : -.06f; // standards.SHOULDER_CROSSFALL = 0.06

            if (kind == 1 && gravel != null && ruralChains != null)
            {
                ruralChains.Add(new RuralChain {
                    axis = axis.ToArray(), right = rights, distance = dist,
                    halfWidth = half, gravelWidth = gravelW, flags = profile
                });
            }

            bool emitGravel = gravel != null && (profile != 0 || n >= 2);
            var gLeftIn = emitGravel ? new Vector3[n] : null;
            var gLeftOut = emitGravel ? new Vector3[n] : null;
            var gLeftUvIn = emitGravel ? new Vector2[n] : null;
            var gLeftUvOut = emitGravel ? new Vector2[n] : null;
            var gRightIn = emitGravel ? new Vector3[n] : null;
            var gRightOut = emitGravel ? new Vector3[n] : null;
            var gRightUvIn = emitGravel ? new Vector2[n] : null;
            var gRightUvOut = emitGravel ? new Vector2[n] : null;
            var gActive = emitGravel ? new bool[n - 1] : null;

            for (int i = 0; i < n; i++)
            {
                if (emitGravel)
                {
                    var r2 = new Vector2(rights[i].x, rights[i].z);
                    var section = new RoadJobs.Side {
                        halfWidth = half, laneWidth = half, gravel = gravelW, gravelGrade = gravelGrade
                    };
                    var st = new RoadJobs.Station {
                        axis = axis[i], right = r2, left = section, rightSide = section
                    };
                    gLeftIn[i] = axis[i] - rights[i] * half;
                    gRightIn[i] = axis[i] + rights[i] * half;
                    gLeftOut[i] = RoadJobs.Sample(st, RoadJobs.Crown - 3).position;
                    gRightOut[i] = RoadJobs.Sample(st, RoadJobs.Crown + 3).position;
                    // Road-aligned UVs at ~4-5 m macro scale so crushed gravel stays sharp (not mip-blurred).
                    float v = dist[i] * 0.20f;
                    gLeftUvIn[i] = new Vector2(0f, v);
                    gLeftUvOut[i] = new Vector2(gravelW * 0.26f, v);
                    gRightUvIn[i] = new Vector2(0f, v);
                    gRightUvOut[i] = new Vector2(gravelW * 0.26f, v);
                }
            }

            for (int i = 0; i < n - 1; i++)
            {
                Vector3 a = axis[i], b = axis[i + 1];
                Vector3 last = rights[i] * half, side = rights[i + 1] * half;
                Quad(a - last, b - side, b + side, a + last);
                float segLen = dist[i + 1] - dist[i];
                float margin = Mathf.Min(dist[i], dist[n - 1] - dist[i + 1]);
                bool shoulderHere = gravel != null && (profile != 0 || margin >= 9f);
                if (shoulderHere)
                {
                    gActive[i] = true;
                    if (paint != null && (profile & 16) == 0)
                    {
                        Stripe(paint, a, b, last, side, -(half - 0.2f), half);
                        Stripe(paint, a, b, last, side, half - 0.2f, half);
                    }
                    // WORKING_VALUE: 4 m paint / 8 m gap. KTLR carries phase over trimmed junctions.
                    if (paint != null)
                        for (float dash = Mathf.Floor(dist[i] / 12f) * 12f; dash < dist[i] + segLen; dash += 12f)
                        {
                            float t0 = Mathf.Max(0, (dash - dist[i]) / segLen);
                            float t1 = Mathf.Min(1, (dash + 4 - dist[i]) / segLen);
                            if (t0 < t1) Stripe(paint, Vector3.Lerp(a, b, t0), Vector3.Lerp(a, b, t1),
                                Vector3.Lerp(last, side, t0), Vector3.Lerp(last, side, t1), 0, half);
                        }
                }
            }

            if (emitGravel)
            {
                gravel.AddStrip(gLeftOut, gLeftIn, gActive, 255, 255, gLeftUvOut, gLeftUvIn);
                gravel.AddStrip(gRightIn, gRightOut, gActive, 255, 255, gRightUvIn, gRightUvOut);
            }
        }

        static float SmoothStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        static float SampleBilinear(TerrainJobs.Grid grid, float worldX, float worldZ)
        {
            float scale = grid.unitsPerMetre;
            float maxCoord = grid.columns * grid.Size;
            float gx = Mathf.Clamp((worldX - grid.northWest.x) * scale, 0f, maxCoord);
            float gz = Mathf.Clamp((grid.northWest.z - worldZ) * scale, 0f, maxCoord);
            int x0 = Mathf.Min(grid.columns * grid.Size - 1, Mathf.FloorToInt(gx));
            int z0 = Mathf.Min(grid.rows * grid.Size - 1, Mathf.FloorToInt(gz));
            float fx = gx - x0, fz = gz - z0;
            float h00 = grid.Height(x0, z0), h10 = grid.Height(x0 + 1, z0);
            float h01 = grid.Height(x0, z0 + 1), h11 = grid.Height(x0 + 1, z0 + 1);
            return Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fz) + grid.northWest.y;
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-6f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return Vector2.Distance(p, a + ab * t);
        }

        static float[] BoxSmooth(float[] values, int radius, int passes)
        {
            int n = values.Length;
            var a = (float[])values.Clone();
            var b = new float[n];
            for (int pass = 0; pass < passes; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    int lo = Mathf.Max(0, i - radius), hi = Mathf.Min(n - 1, i + radius);
                    float sum = 0f;
                    for (int j = lo; j <= hi; j++) sum += a[j];
                    b[i] = sum / (hi - lo + 1);
                }
                (a, b) = (b, a);
            }
            return a;
        }

        // Build continuous road-aligned rural ditch cross-section from RoadJobs.Sample:
        // gravel outer edge -> inner slope (1:1.9) -> flat ditch bottom (0.45 m) ->
        // backslope (1:1.9) -> smooth grassy tie-in berm to the cut NMT boundary.
        public static void BuildRuralDitch(RuralChain chain, TerrainJobs.Grid grid,
            List<Vector2[]> otherRoads, Geometry ditch, List<RoadJobs.Footprint> footprints)
        {
            const float ditchDepthFull = 0.48f;  // matches measured DK65 base.ktl ditch (~0.48-0.50 m)
            const float ditchSlope = 1.9f;       // WORKING_VALUE: gentle grassed rural slope
            const float ditchBottom = 0.45f;     // standards.DITCH_BOTTOM_W ~0.40 m
            const float gravelGrade = -0.06f;    // standards.SHOULDER_CROSSFALL
            const float tieMargin = 1.25f;       // WORKING_VALUE: outer berm width to clear lidar ditch

            int n = chain.axis.Length;
            if (n < 2) return;
            float total = chain.distance[n - 1];
            if (total < 45f) return;
            float uGravel = chain.halfWidth + chain.gravelWidth;
            float xTieFull = uGravel + ditchDepthFull * ditchSlope + ditchBottom + ditchDepthFull * ditchSlope + tieMargin;

            float minCX = float.MaxValue, maxCX = float.MinValue, minCZ = float.MaxValue, maxCZ = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = chain.axis[i];
                if (a.x < minCX) minCX = a.x;
                if (a.x > maxCX) maxCX = a.x;
                if (a.z < minCZ) minCZ = a.z;
                if (a.z > maxCZ) maxCZ = a.z;
            }
            float pad = xTieFull + 12f;
            List<Vector2[]> nearRoads = null;
            if (otherRoads != null)
            {
                for (int r = 0; r < otherRoads.Count; r++)
                {
                    var seg = otherRoads[r];
                    if (Mathf.Max(seg[0].x, seg[1].x) >= minCX - pad && Mathf.Min(seg[0].x, seg[1].x) <= maxCX + pad &&
                        Mathf.Max(seg[0].y, seg[1].y) >= minCZ - pad && Mathf.Min(seg[0].y, seg[1].y) <= maxCZ + pad)
                    {
                        (nearRoads ??= new List<Vector2[]>()).Add(seg);
                    }
                }
            }

            var sideDepth = new float[2][];
            var sideT = new float[2][];
            var p3 = new Vector3[2][];
            var p4 = new Vector3[2][];
            var p5 = new Vector3[2][];
            var p6 = new Vector3[2][];
            var p7 = new Vector3[2][];

            for (int sIdx = 0; sIdx < 2; sIdx++)
            {
                int sign = sIdx == 0 ? -1 : 1;
                sideDepth[sIdx] = new float[n];
                sideT[sIdx] = new float[n];
                var rawGround = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float marginStart = (chain.flags & 4) != 0 ? chain.distance[i] : float.MaxValue;
                    float marginEnd = (chain.flags & 8) != 0 ? total - chain.distance[i] : float.MaxValue;
                    float t = SmoothStep((Mathf.Min(marginStart, marginEnd) - 2f) / 12f);

                    Vector3 probe = chain.axis[i] + chain.right[i] * (sign * (uGravel + 1.3f));
                    Vector2 probe2 = new Vector2(probe.x, probe.z);
                    if (nearRoads != null && t > 0f)
                    {
                        float minDist = float.MaxValue;
                        for (int r = 0; r < nearRoads.Count; r++)
                        {
                            float d = DistanceToSegment(probe2, nearRoads[r][0], nearRoads[r][1]);
                            if (d < minDist) minDist = d;
                        }
                        if (minDist < 13f) t *= SmoothStep((minDist - 7.5f) / 5.5f);
                    }
                    sideT[sIdx][i] = t;
                    sideDepth[sIdx][i] = ditchDepthFull * t;

                    Vector3 tiePos = chain.axis[i] + chain.right[i] * (sign * xTieFull);
                    rawGround[i] = SampleBilinear(grid, tiePos.x, tiePos.z);
                }

                // Smooth outer ground height longitudinally (~18 m window) so no 2 m lidar wave enters the backslope.
                float[] smoothGround = BoxSmooth(rawGround, 3, 3);
                p3[sIdx] = new Vector3[n];
                p4[sIdx] = new Vector3[n];
                p5[sIdx] = new Vector3[n];
                p6[sIdx] = new Vector3[n];
                p7[sIdx] = new Vector3[n];

                for (int i = 0; i < n; i++)
                {
                    float d = sideDepth[sIdx][i];
                    float t = sideT[sIdx][i];
                    var section = new RoadJobs.Side {
                        halfWidth = chain.halfWidth, laneWidth = chain.halfWidth,
                        gravel = chain.gravelWidth, gravelGrade = gravelGrade,
                        depth = d, bankRunPerRise = ditchSlope, bottom = ditchBottom
                    };
                    var st = new RoadJobs.Station {
                        axis = chain.axis[i], right = new Vector2(chain.right[i].x, chain.right[i].z),
                        left = section, rightSide = section
                    };
                    Vector3 v3 = RoadJobs.Sample(st, RoadJobs.Crown + sign * 3).position;
                    p3[sIdx][i] = v3;
                    if (d <= 0.01f)
                    {
                        p4[sIdx][i] = p5[sIdx][i] = p6[sIdx][i] = p7[sIdx][i] = v3;
                        continue;
                    }
                    Vector3 v4 = RoadJobs.Sample(st, RoadJobs.Crown + sign * 4).position;
                    Vector3 v5 = RoadJobs.Sample(st, RoadJobs.Crown + sign * 5).position;
                    float u5 = uGravel + d * ditchSlope + ditchBottom;
                    float yTarget = Mathf.Lerp(v3.y, smoothGround[i], t);
                    yTarget = Mathf.Max(v5.y + 0.12f * (d / ditchDepthFull), yTarget);
                    float runBack = Mathf.Clamp((yTarget - v5.y) * ditchSlope, 0.25f * (d / ditchDepthFull), 1.85f);
                    float xBack = u5 + runBack;
                    float xTie = Mathf.Lerp(uGravel, Mathf.Max(xBack + 0.65f, xTieFull), t);

                    p4[sIdx][i] = v4;
                    p5[sIdx][i] = v5;
                    p6[sIdx][i] = chain.axis[i] + chain.right[i] * (sign * xBack);
                    p7[sIdx][i] = chain.axis[i] + chain.right[i] * (sign * xTie);
                    // Match exact NMT elevation at the cut rim so JoinRims flanges stay invisible (~0 cm height step).
                    float exactNmt = SampleBilinear(grid, p7[sIdx][i].x, p7[sIdx][i].z);
                    p7[sIdx][i].y = Mathf.Lerp(v3.y, exactNmt, t);
                    // Blend backslope top slightly with outer rim to prevent a 1-pixel shadow crease on cross slopes.
                    p6[sIdx][i].y = Mathf.Max(v5.y + 0.12f * (d / ditchDepthFull), Mathf.Lerp(yTarget, p7[sIdx][i].y, 0.35f));
                }
            }

            var activeL = new bool[n - 1];
            var activeR = new bool[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                activeL[i] = sideDepth[0][i] > 0.01f || sideDepth[0][i + 1] > 0.01f;
                activeR[i] = sideDepth[1][i] > 0.01f || sideDepth[1][i + 1] > 0.01f;
                if (activeL[i] || activeR[i])
                {
                    var fp = new RoadJobs.Footprint {
                        left0 = p7[0][i], left1 = p7[0][i + 1],
                        right1 = p7[1][i + 1], right0 = p7[1][i]
                    };
                    if (fp.Valid) footprints.Add(fp);
                }
            }

            // Left side (outer -> inner) and right side (inner -> outer) keep +Y winding.
            // Subtle bottom AO: 232 at ditch bottom, 250 at gravel lip, 252 at backslope top, 255 at outer tie-in.
            ditch.AddStrip(p4[0], p3[0], activeL, 232, 250, hasColors: true);
            ditch.AddStrip(p5[0], p4[0], activeL, 232, 232, hasColors: true);
            ditch.AddStrip(p6[0], p5[0], activeL, 252, 232, hasColors: true);
            ditch.AddStrip(p7[0], p6[0], activeL, 255, 252, hasColors: true);

            ditch.AddStrip(p3[1], p4[1], activeR, 250, 232, hasColors: true);
            ditch.AddStrip(p4[1], p5[1], activeR, 232, 232, hasColors: true);
            ditch.AddStrip(p5[1], p6[1], activeR, 232, 252, hasColors: true);
            ditch.AddStrip(p6[1], p7[1], activeR, 252, 255, hasColors: true);
        }

        // Subtract rural road+ditch footprints from one TerrainJobs patch MeshData and
        // emit smooth-normal terrain triangles plus upward-oriented grass rim flanges.
        public static void EmitCutTerrain(Mesh.MeshData data, TerrainJobs.Grid grid,
            List<RoadJobs.Footprint> footprints, Geometry terrainOut, Geometry flangeOut)
        {
            var verts = data.GetVertexData<TerrainJobs.Vertex>();
            var tris = data.GetIndexData<int>();
            int triCount = data.GetSubMesh(0).indexCount / 3;

            var srcTris = new NativeArray<RoadJobs.Triangle>(triCount, Allocator.TempJob);
            var fps = new NativeArray<RoadJobs.Footprint>(footprints.ToArray(), Allocator.TempJob);
            var offsets = new NativeArray<int>(triCount + 1, Allocator.TempJob);
            var fpMinX = new float[fps.Length];
            var fpMaxX = new float[fps.Length];
            var fpMinZ = new float[fps.Length];
            var fpMaxZ = new float[fps.Length];
            for (int f = 0; f < fps.Length; f++)
            {
                var fp = fps[f];
                fpMinX[f] = Mathf.Min(Mathf.Min(fp.left0.x, fp.left1.x), Mathf.Min(fp.right0.x, fp.right1.x));
                fpMaxX[f] = Mathf.Max(Mathf.Max(fp.left0.x, fp.left1.x), Mathf.Max(fp.right0.x, fp.right1.x));
                fpMinZ[f] = Mathf.Min(Mathf.Min(fp.left0.z, fp.left1.z), Mathf.Min(fp.right0.z, fp.right1.z));
                fpMaxZ[f] = Mathf.Max(Mathf.Max(fp.left0.z, fp.left1.z), Mathf.Max(fp.right0.z, fp.right1.z));
            }
            var candList = new List<int>(triCount * 2);

            try
            {
                for (int i = 0; i < triCount; i++)
                {
                    Vector3 a = verts[tris[i * 3]].position;
                    Vector3 b = verts[tris[i * 3 + 1]].position;
                    Vector3 c = verts[tris[i * 3 + 2]].position;
                    srcTris[i] = new RoadJobs.Triangle(a, b, c);
                    float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
                    float maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
                    float minZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z));
                    float maxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z));
                    offsets[i] = candList.Count;
                    for (int f = 0; f < fps.Length; f++)
                    {
                        if (maxX >= fpMinX[f] && minX <= fpMaxX[f] && maxZ >= fpMinZ[f] && minZ <= fpMaxZ[f])
                            candList.Add(f);
                    }
                }
                offsets[triCount] = candList.Count;

                using var candidates = new NativeArray<int>(candList.ToArray(), Allocator.TempJob);
                using var result = new NativeList<RoadJobs.Triangle>(triCount, Allocator.TempJob);
                using var scratch = new NativeList<RoadJobs.Triangle>(16, Allocator.TempJob);
                using var flanges = new NativeList<RoadJobs.Triangle>(64, Allocator.TempJob);

                new RoadJobs.CutTerrain {
                    terrain = srcTris, footprints = fps, offsets = offsets,
                    candidates = candidates, result = result, scratch = scratch, flanges = flanges
                }.Run();

                for (int i = 0; i < result.Length; i++)
                    AddGridTriangle(terrainOut, result[i], grid);
                for (int i = 0; i < flanges.Length; i++)
                    AddFlangeTriangle(flangeOut, flanges[i], grid);
            }
            finally
            {
                srcTris.Dispose();
                fps.Dispose();
                offsets.Dispose();
            }
        }

        static Vector3 GridNormal(TerrainJobs.Grid grid, Vector3 p)
        {
            float scale = grid.unitsPerMetre;
            int max = grid.columns * grid.Size;
            int x = Mathf.Clamp(Mathf.RoundToInt((p.x - grid.northWest.x) * scale), 0, max);
            int z = Mathf.Clamp(Mathf.RoundToInt((grid.northWest.z - p.z) * scale), 0, max);
            int l = Mathf.Max(0, x - 1), r = Mathf.Min(max, x + 1);
            int t = Mathf.Max(0, z - 1), b = Mathf.Min(max, z + 1);
            float dx = (grid.Height(l, z) - grid.Height(r, z)) * scale / (r - l);
            float dz = (grid.Height(x, b) - grid.Height(x, t)) * scale / (b - t);
            return new Vector3(dx, 1f, dz).normalized;
        }

        static void AddGridTriangle(Geometry g, RoadJobs.Triangle tri, TerrainJobs.Grid grid)
        {
            int k = g.points.Count;
            g.points.Add(tri.a); g.points.Add(tri.b); g.points.Add(tri.c);
            g.normals.Add(GridNormal(grid, tri.a));
            g.normals.Add(GridNormal(grid, tri.b));
            g.normals.Add(GridNormal(grid, tri.c));
            g.uvs.Add(new Vector2(tri.a.x, tri.a.z));
            g.uvs.Add(new Vector2(tri.b.x, tri.b.z));
            g.uvs.Add(new Vector2(tri.c.x, tri.c.z));
            g.colors.Add(new Color32(255, 0, 100, 0));
            g.colors.Add(new Color32(255, 0, 100, 0));
            g.colors.Add(new Color32(255, 0, 100, 0));
            g.indices.Add(k); g.indices.Add(k + 1); g.indices.Add(k + 2);
        }

        static void AddFlangeTriangle(Geometry g, RoadJobs.Triangle tri, TerrainJobs.Grid grid)
        {
            Vector3 a = tri.a, b = tri.b, c = tri.c;
            if (Vector3.Cross(b - a, c - a).y < 0f) (b, c) = (c, b);
            int k = g.points.Count;
            g.points.Add(a); g.points.Add(b); g.points.Add(c);
            g.normals.Add(GridNormal(grid, a));
            g.normals.Add(GridNormal(grid, b));
            g.normals.Add(GridNormal(grid, c));
            g.colors.Add(new Color32(0, 0, 100, 255));
            g.colors.Add(new Color32(0, 0, 100, 255));
            g.colors.Add(new Color32(0, 0, 100, 255));
            g.indices.Add(k); g.indices.Add(k + 1); g.indices.Add(k + 2);
        }

        static void Stripe(Geometry paint, Vector3 a, Vector3 b, Vector3 start, Vector3 end, float x, float half)
        {
            // WORKING_VALUE. Interpolate on the same two triangles as the road.
            float u = (x-.06f)/half, v = (x+.06f)/half;
            a.y += .012f;
            b.y += .012f;
            var l = Vector3.Lerp(a-start,b+end,(u+1)*.5f);
            var r = Vector3.Lerp(a-start,b+end,(v+1)*.5f);
            paint.Quad(a+start*u,l,r,a+start*v);
            paint.Quad(l,b+end*u,b+end*v,r);
        }

        public void Publish(Transform root, Material material, bool solid)
        {
            if (points.Count == 0) return;
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetTriangles(indices,0);
            if (normals.Count==points.Count) mesh.SetNormals(normals);
            else mesh.RecalculateNormals();
            if (colors.Count==points.Count) mesh.SetColors(colors);
            if (uvs.Count==points.Count) mesh.SetUVs(0,uvs);
            else
            {
                var uv = new Vector2[points.Count];
                for (int i=0; i<points.Count; i++)
                    uv[i] = new Vector2(points[i].x+points[i].y,points[i].z+points[i].y)*0.2f;
                mesh.uv = uv;
            }
            mesh.RecalculateTangents();
            var go = new GameObject(material.name);
            go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (solid) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            points.Clear();
            indices.Clear();
            normals.Clear();
            uvs.Clear();
            colors.Clear();
        }
    }
}
