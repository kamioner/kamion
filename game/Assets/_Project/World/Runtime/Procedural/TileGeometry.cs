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
        public readonly List<int> indices = new();

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int k = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            indices.Add(k); indices.Add(k+2); indices.Add(k+3);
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

        public void Junction(List<JunctionJobs.Edge> edges, List<List<JunctionJobs.Point>> ringPoints=null)
        {
            bool skirt = ringPoints!=null;
            using var source = new NativeArray<JunctionJobs.Edge>(edges.ToArray(),Allocator.TempJob);
            using var scratch = new NativeArray<JunctionJobs.Crossing>(edges.Count,Allocator.TempJob);
            using var rows = new NativeArray<long>(edges.Count,Allocator.TempJob);
            using var triangles = new NativeList<JunctionJobs.Triangle>(Allocator.TempJob);
            using var status = new NativeArray<int>(1,Allocator.TempJob);
            new JunctionJobs { Edges=source, Scratch=scratch, Rows=rows, Output=triangles, Status=status }.Run();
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

        public void Road(BinaryReader input, Geometry gravel = null, Geometry paint = null, int profile = 0)
        {
            float distance = (profile & 3)==1 ? input.ReadUInt16()*.01f : 0f;
            input.ReadUInt32(); // node pair
            float half = input.ReadUInt16()*0.005f;
            int count = input.ReadUInt16();
            // Suppress lateral shoulder/dash on tiny doubly-trimmed junction connector stubs (e.g. <1 m remnant).
            bool stub = (profile & 64) != 0 && (profile & 12) == 12 && count <= 2;
            if (stub) { gravel = null; paint = null; }
            var a = Point(input) + Vector3.up*0.08f;
            Vector3 last = default;
            for (int i=1; i<count; i++)
            {
                var b = Point(input) + Vector3.up*0.08f;
                var side = Vector3.Cross(Vector3.up,b-a).normalized*half;
                if (side.sqrMagnitude == 0) continue;
                if (last == default) last = side;
                Quad(a-last,b-side,b+side,a+last);
                float length = Vector3.Distance(a,b);
                if (gravel != null)
                {
                    // WORKING_VALUE: rural primary 1.0 m, paved side road 0.75 m (PTB2022 § 23 ust. 10),
                    // unpaved side road 0.50 m tapered verge so dirt/gravel tracks never float as bare ribbons.
                    int kind = profile & 3;
                    float margin = Mathf.Min(distance, (count-1-i)*length);
                    if (profile != 0 || margin >= 9)
                    {
                        float shoulderW = kind==2 ? .75f : kind==3 ? .50f : 1f;
                        float shoulderGrade = kind==2 ? -0.06f : kind==3 ? -0.10f : -0.05f;
                        var section = new RoadJobs.Side { halfWidth=half, laneWidth=half, gravel=shoulderW, gravelGrade=shoulderGrade };
                        var from = new RoadJobs.Station { axis=a, right=new Vector2(last.x,last.z)/half, left=section, rightSide=section };
                        var to = new RoadJobs.Station { axis=b, right=new Vector2(side.x,side.z)/half, left=section, rightSide=section };
                        for (int sign=-1; sign<=1; sign+=2)
                        {
                            var p = RoadJobs.Sample(from,RoadJobs.Crown+sign*3).position;
                            var q = RoadJobs.Sample(to,RoadJobs.Crown+sign*3).position;
                            if (sign<0) gravel.Quad(p,q,b-side,a-last);
                            else gravel.Quad(a+last,b+side,q,p);
                            if (paint != null && (profile & 16)==0) Stripe(paint,a,b,last,side,sign*(half-.2f),half);
                        }
                        // WORKING_VALUE: 4 m paint / 8 m gap. KTLR/KTLS carry phase over trimmed junctions.
                        if (paint != null)
                        for (float dash = Mathf.Floor(distance/12)*12; dash<distance+length; dash+=12)
                        {
                            float t0 = Mathf.Max(0,(dash-distance)/length);
                            float t1 = Mathf.Min(1,(dash+4-distance)/length);
                            if (t0<t1) Stripe(paint,Vector3.Lerp(a,b,t0),Vector3.Lerp(a,b,t1),
                                Vector3.Lerp(last,side,t0),Vector3.Lerp(last,side,t1),0,half);
                        }
                    }
                }
                distance += length;
                last = side;
                a = b;
            }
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
            mesh.RecalculateNormals();
            var uv = new Vector2[points.Count];
            for (int i=0; i<points.Count; i++)
                uv[i] = new Vector2(points[i].x+points[i].y,points[i].z+points[i].y)*0.2f;
            mesh.uv = uv;
            mesh.RecalculateTangents();
            var go = new GameObject(material.name);
            go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (solid) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            points.Clear();
            indices.Clear();
        }
    }
}

