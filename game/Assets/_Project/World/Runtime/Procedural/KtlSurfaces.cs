using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using static Game.World.Import.MiniJson;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        IEnumerable<GameObject> Buildings(BinaryReader r,int count)
        {
            Require(r.ReadInt32()==count);
            var houses=new List<BuildingJobs.House>();
            var rings=new List<BuildingJobs.Ring>();
            var points=new List<Vector2>();
            for (int i=0; i<count; i++)
            {
                if (i%128==127) yield return null; // WORKING_VALUE
                int flags=r.ReadByte();
                Require(flags<=3);
                bool wide=(flags&1)!=0;
                r.ReadUInt32();
                for (int j=0;j<5;j++) Text(r,r.ReadUInt16());
                int mask=r.ReadByte();
                Require(mask<16 && (mask&2)!=0);
                float y=(mask&1)!=0 ? checked(baseCm+Value(r,wide))*.01f : 0;
                float h=Value(r,wide)*.01f;
                if ((mask&4)!=0) Value(r,wide);
                if ((mask&8)!=0) Value(r,wide);
                int first=rings.Count, n=r.ReadUInt16();
                Require(n>0 && h>0);
                for (int j=0;j<n;j++)
                {
                    int size=r.ReadUInt16();
                    Require(size>=3);
                    rings.Add(new BuildingJobs.Ring { First=points.Count, Count=size });
                    for (int k=0;k<size;k++)
                        points.Add(new Vector2(Value(r,wide)*.04f-1024,Value(r,wide)*.04f-1024));
                }
                if ((flags&2)!=0) continue; // context belongs to another tile
                if ((mask&1)==0) y=Height(points[rings[first].First]);
                houses.Add(new BuildingJobs.House { FirstRing=first,RingCount=n,Ground=y,
                    Eave=y+h,Ridge=y+h,Wall=0,Roof=1 });
            }
            End(r);
            if (houses.Count==0) yield break;
            const Allocator alloc=Allocator.Persistent;
            using var buildings=new NativeArray<BuildingJobs.House>(houses.ToArray(),alloc);
            using var contours=new NativeArray<BuildingJobs.Ring>(rings.ToArray(),alloc);
            using var nodes=new NativeArray<Vector2>(points.ToArray(),alloc);
            using var firstRows=new NativeArray<int>(points.Count,alloc);
            using var rows=new NativeArray<BuildingJobs.Row>(0,alloc);
            using var openings=new NativeArray<BuildingJobs.Opening>(0,alloc);
            using var cuts=new NativeList<float>(alloc);
            using var hits=new NativeList<BuildingJobs.Crossing>(alloc);
            using var verts=new NativeList<BuildingJobs.Vertex>(alloc);
            using var tris=new NativeList<BuildingJobs.Triangle>(alloc);
            var job=new BuildingJobs { Houses=buildings,Rings=contours,Points=nodes,FirstRow=firstRows,
                Rows=rows,Openings=openings,Cuts=cuts,Hits=hits,Vertices=verts,Triangles=tris }.Schedule();
            try
            {
                JobHandle.ScheduleBatchedJobs();
                while (!job.IsCompleted) yield return null;
            }
            finally { job.Complete(); }
            var walls=new Geometry();
            var roofs=new Geometry();
            for (int index=0;index<tris.Length;index++)
            {
                if ((index & 2047)==2047) yield return null; // WORKING_VALUE
                var t=tris[index];
                var g=t.Material==0 ? walls : roofs;
                Add(t.A); Add(t.B); Add(t.C);
                void Add(int k) { g.indices.Add(g.points.Count); g.points.Add(verts[k].Position); }
            }
            Require(walls.points.Count>0 && roofs.points.Count>0);
            foreach (var step in Solid(walls,Surface("Walls",new Color(.72f,.67f,.57f)))) yield return step;
            yield return null;
            Publish(roofs,Surface("Roofs",new Color(.39f,.29f,.25f)));
        }

        // GRF1 provides axes only. WORKING_VALUE widths, gravel, NMT clearance and spacing.
        IEnumerable<GameObject> Roads(BinaryReader r,int count)
        {
            var graph=Json(r,"GRF1");
            var edges=Arr(graph["edges"]);
            Require(edges.Count==count);
            if (count==0) yield break;
            var pavement=new Geometry();
            var gravel=new Geometry();
            var parts=new List<ContactStrip.Part>();
            var nodes=new Dictionary<Vector2,(int degree,float radius)>();
            int stations=0;
            foreach (var item in edges)
            {
                var edge=Obj(item);
                var coords=Arr(edge["coords_cm4"]);
                Require(coords.Count>=2);
                float half=Str(edge["highway"]) switch {
                    "primary" or "trunk" or "motorway" => 3.5f,
                    "service" or "track" => 1.75f, _ => 3f };
                var side=new RoadJobs.Side { halfWidth=half,laneWidth=half,gravel=.75f,gravelGrade=-.05f };
                var profiles=edge.TryGetValue("profiles_delta_cm",out var value) ? Arr(value) : null;
                int segment=0;
                Vector2 a=default;
                for (int i=0;i<coords.Count;i++)
                {
                    var pair=Arr(coords[i]);
                    Require(pair.Count==2);
                    var b=new Vector2((float)Num(pair[0])*.04f-1024,(float)Num(pair[1])*.04f-1024);
                    Require(Mathf.Abs(b.x)<=1024 && Mathf.Abs(b.y)<=1024);
                    if (i==0) { a=b; continue; }
                    if (a==b) continue;
                    Note(a); Note(b);
                    void Note(Vector2 v)
                    {
                        nodes.TryGetValue(v,out var entry);
                        nodes[v]=(entry.degree+1,Mathf.Max(entry.radius,half));
                    }
                    var dir=(b-a).normalized;
                    int steps=Mathf.CeilToInt((b-a).magnitude/2);
                    Require(steps>0 && steps<2048);
                    List<object> rows=null;
                    if (profiles!=null)
                    {
                        Require(segment<profiles.Count);
                        rows=Arr(profiles[segment++]);
                        Require(rows.Count>=2 && rows.Count<=2048);
                        steps=rows.Count-1;
                    }
                    var profile=new ContactStrip.Point[(steps+1)*5];
                    var previous=new Vector3[5];
                    var current=new Vector3[5];
                    for (int j=0;j<=steps;j++)
                    {
                        if (++stations%512==0) yield return null; // WORKING_VALUE
                        var v=Vector2.Lerp(a,b,j/(float)steps);
                        var row=rows==null ? null : Arr(rows[j]);
                        Require(row==null || row.Count==5);
                        var station=new RoadJobs.Station { axis=new Vector3(v.x,Height(v)+.08f,v.y),
                            right=new Vector2(dir.y,-dir.x), left=side,rightSide=side };
                        for (int k=0;k<5;k++)
                        {
                            ContactStrip.Point q;
                            if (row!=null)
                            {
                                var xyz=Arr(row[k]);
                                Require(xyz.Count==3);
                                int Code(int index)
                                {
                                    double n=Num(xyz[index]);
                                    Require(n==Math.Truncate(n));
                                    return checked((int)n);
                                }
                                var last=j==0 ? default(ContactStrip.Point) : profile[(j-1)*5+k];
                                q=new ContactStrip.Point(checked(last.E+Code(0)),
                                    checked(last.U+Code(1)),checked(last.N+Code(2)));
                                Require(Mathf.Abs(q.Metres.y-station.axis.y)<100);
                                // WORKING_VALUE bounds incl. miter and cm rounding.
                                float limit=k==2 ? .02f : 6.5f;
                                Require(Mathf.Abs(q.Metres.x-v.x)<=limit && Mathf.Abs(q.Metres.z-v.y)<=limit);
                            }
                            else
                            {
                                var p=RoadJobs.Sample(station,RoadJobs.Crown+(k==0 ? -3 : k==4 ? 3 : k-2)).position;
                                q=new ContactStrip.Point(Mathf.RoundToInt(p.x*100),Mathf.RoundToInt(p.y*100),Mathf.RoundToInt(p.z*100));
                            }
                            profile[j*5+k]=q;
                            current[k]=q.Metres;
                            if (j>0 && k>0) (k==1 || k==4 ? gravel : pavement).Quad(
                                previous[k-1],current[k-1],current[k],previous[k]);
                        }
                        (previous,current)=(current,previous);
                    }
                    parts.Add(new ContactStrip.Part((ulong)parts.Count,0,profile));
                    a=b;
                }
                Require(profiles==null || segment==profiles.Count);
            }
            Require(parts.Count>0);
            contact=new ContactStrip(parts.ToArray());
            yield return null;
            var contactMesh=contact.PrepareMesh();
            Require(contactMesh);
            foreach (var step in Cook(contactMesh)) yield return step;
            yield return null;
            contact.Attach(gameObject,Array.Empty<BoxCollider>(),Vector3.zero,0);
            var asphalt=Surface("Asphalt",new Color(.26f,.26f,.25f));
            yield return null;
            Publish(pavement,asphalt);
            yield return null;
            Publish(gravel,Surface("Gravel",new Color(.50f,.46f,.40f)));
            var junctions=new Geometry();
            foreach (var pair in nodes)
            {
                if (pair.Value.degree<3) continue;
                // WORKING_VALUE junction apron for shared GRF1 nodes without contour records.
                var contour=new List<JunctionJobs.Edge>();
                JunctionJobs.Point At(int k)
                {
                    float angle=k*Mathf.PI/8;
                    var v=pair.Key+pair.Value.radius*new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    return new JunctionJobs.Point { E=Mathf.RoundToInt((v.x+1024)*100),
                        N=Mathf.RoundToInt((v.y+1024)*100), U=Mathf.RoundToInt(Height(v)*100)+1 };
                }
                for (int k=0;k<16;k++) contour.Add(new JunctionJobs.Edge { A=At(k), B=At((k+1)%16) });
                junctions.Junction(contour);
            }
            foreach (var step in Solid(junctions,asphalt)) yield return step;
        }
    }
}
