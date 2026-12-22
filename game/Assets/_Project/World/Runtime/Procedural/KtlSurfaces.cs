using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;
using static Game.World.Import.MiniJson;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        // Legacy GRF1 without profiles. WORKING_VALUE widths, gravel, NMT clearance and spacing.
        IEnumerable<GameObject> Roads(List<object> edges)
        {
            var regionId=GetComponent<Game.World.WorldRegionRoot>().regionId;
            if (edges.Count==0) yield break;
            var roadMaterial=Surface("Asphalt",new Color(.26f,.26f,.25f));
            var gravelMaterial=Surface("Gravel",new Color(.50f,.46f,.40f));
            var pavement=new Geometry();
            var gravel=new Geometry();
            var parts=new List<ContactStrip.Part>();
            var nodes=new Dictionary<Vector2,(int degree,float radius)>();
            var strips=new List<(Geometry pavement,Geometry gravel)>();
            foreach(var _ in Prepare(PlanRoads)) yield return null;
            Phase="RoadMeshes";
            foreach(var strip in strips)
            {
                Publish(strip.pavement,roadMaterial);
                yield return null;
                Publish(strip.gravel,gravelMaterial);
                yield return null;
            }

            void PlanRoads()
            {
                foreach (var item in edges)
                {
                    var edge=Obj(item);
                    var coords=Arr(edge["coords_cm4"]);
                    Require(coords.Count>=2);
                    float half=KtlMargins.HalfWidth(Str(edge["highway"]));
                    if (edge.TryGetValue("half_width_cm",out var width))
                    {
                        Require(edge.ContainsKey("profiles_delta_cm") && width is double && Num(width)>0 && Num(width)<=350);
                        half=(float)Num(width)*.01f;
                    }
                    var side=new RoadJobs.Side { halfWidth=half,laneWidth=half,gravel=.75f,gravelGrade=-.05f };
                    var profiles=edge.TryGetValue("profiles_delta_cm",out var value) ? Arr(value) : null;
                    int segment=0;
                    Vector2 a=default;
                    for (int i=0;i<coords.Count;i++)
                    {
                        var pair=Arr(coords[i]);
                        Require(pair.Count==2);
                        var b=new Vector2((float)Num(pair[0])/25f-1024,(float)Num(pair[1])/25f-1024);
                        Require(Mathf.Abs(b.x)<=1024 && Mathf.Abs(b.y)<=1024);
                        if (i==0) { a=b; continue; }
                        if (a==b) continue;
                        Note(a); Note(b);
                        forest.Road(a.x,a.y,b.x,b.y,half+side.gravel);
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
                                        Require(xyz[index] is double);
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
                                if (a.x==1024 || b.x==1024)
                                {
                                    var fit=SceneContact.Fit(regionId,
                                        a.x==1024 ? a.y : b.y,v.x,v.y,b.x==1024,k,q.E,q.U,q.N);
                                    q=new ContactStrip.Point(fit.e,fit.h,fit.n);
                                }
                                profile[j*5+k]=q;
                                current[k]=q.Metres;
                                if (j>0 && k>0) (k==1 || k==4 ? gravel : pavement).Quad(
                                    previous[k-1],current[k-1],current[k],previous[k]);
                            }
                            (previous,current)=(current,previous);
                        }
                        if (pavement.points.Count>=4096) // WORKING_VALUE, complete segments only
                        {
                            strips.Add((pavement,gravel));
                            pavement=new Geometry();
                            gravel=new Geometry();
                        }
                        parts.Add(new ContactStrip.Part((ulong)parts.Count,0,profile));
                        a=b;
                    }
                    Require(profiles==null || segment==profiles.Count);
                }
                Require(parts.Count>0);
            }
            Phase="RoadContact";
            ContactStrip preparedContact=null;
            foreach (var _ in Prepare(()=>preparedContact=new ContactStrip(parts.ToArray()))) yield return null;
            contact=preparedContact;
            yield return null;
            var contactMesh=contact.PrepareMesh();
            Require(contactMesh);
            yield return null;
            foreach (var step in Cook(contactMesh)) yield return step;
            yield return null;
            contact.Attach(gameObject,Array.Empty<BoxCollider>(),Vector3.zero,0);
            yield return null;
            Publish(pavement,roadMaterial);
            yield return null;
            Publish(gravel,gravelMaterial);
            if (regionId=="podlaskie-090-108")
            {
                var lips=new Geometry();
                foreach (var t in SceneContact.Lips)
                {
                    int i=lips.points.Count;
                    lips.points.Add(new Vector3(1024,t.h,1024-t.x));
                    lips.points.Add(new Vector3(1024,t.h,1024-t.x-t.width));
                    lips.points.Add(new Vector3(1024+t.d,t.dh,1024-t.dx));
                    lips.indices.Add(i);
                    lips.indices.Add(i+(t.width>0 ? 2 : 1));
                    lips.indices.Add(i+(t.width>0 ? 1 : 2));
                }
                foreach (var step in Solid(lips,Surface("Seam gravel",new Color(.50f,.46f,.40f)))) yield return step;
            }
            yield return null;
            Phase="Junctions";
            var chunks=new List<Geometry>();
            foreach(var _ in Prepare(PlanJunctions)) yield return null;
            foreach(var chunk in chunks)
                foreach(var step in Solid(chunk,roadMaterial)) yield return step;

            void PlanJunctions()
            {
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
                    junctions.Junction(contour,worker:true);
                    if (junctions.points.Count>=3072) // WORKING_VALUE
                    {
                        chunks.Add(junctions);
                        junctions=new Geometry();
                    }
                }
                if(junctions.points.Count>0) chunks.Add(junctions);
            }
        }
    }
}
