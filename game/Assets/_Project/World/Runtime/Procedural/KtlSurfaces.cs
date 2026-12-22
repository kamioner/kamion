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
            var roadMaterial=Q10RoadMaterial("Asphalt");
            var gravelMaterial=Q10RoadMaterial("Gravel");
            var strips=new List<(Geometry mesh,bool gravel)>();
            var parts=new List<(ContactStrip.Point[] profile,float start)>();
            var nodes=new Dictionary<Vector2,(int degree,float radius,float height)>();
            ContactStrip preparedContact=null;
            foreach(var _ in Prepare(PlanRoads)) yield return null;
            contact=preparedContact;
            Phase="RoadMeshes";
            foreach(var strip in strips)
            {
                Publish(strip.mesh,strip.gravel ? gravelMaterial : roadMaterial);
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
                    float chain=0;
                    Vector2 a=default;
                    for (int i=0;i<coords.Count;i++)
                    {
                        var pair=Arr(coords[i]);
                        Require(pair.Count==2);
                        var b=new Vector2((float)Num(pair[0])/25f-1024,(float)Num(pair[1])/25f-1024);
                        Require(Mathf.Abs(b.x)<=1024 && Mathf.Abs(b.y)<=1024);
                        if (i==0) { a=b; continue; }
                        if (a==b) continue;

                        forest.Road(a.x,a.y,b.x,b.y,half+side.gravel);
                        void Note(Vector2 v,float y)
                        {
                            nodes.TryGetValue(v,out var entry);
                            nodes[v]=(entry.degree+1,Mathf.Max(entry.radius,half),entry.degree==0 ? y : entry.height);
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
                            }
                        }
                        Note(a,profile[2].Metres.y);
                        Note(b,profile[profile.Length-3].Metres.y);
                        parts.Add((profile,chain));
                        chain+=(b-a).magnitude;
                        a=b;
                    }
                    Require(profiles==null || segment==profiles.Count);
                }
                Require(parts.Count>0);
                var cut=new Q10RoadCut();
                var batch=new Geometry();
                void Flush(bool shoulder)
                {
                    if(batch.points.Count==0) return;
                    strips.Add((batch,shoulder));
                    batch=new Geometry();
                }
                void Lanes(bool shoulder)
                {
                    for(int i=0;i<parts.Count;i++)
                    {
                        var (row,distance)=parts[i];
                        for(int j=5;j<row.Length;j+=5)
                        {
                            var delta=row[j+2].Metres-row[j-3].Metres;
                            float end=distance+new Vector2(delta.x,delta.z).magnitude;
                            for(int k=0;k<4;k++)
                            {
                                if((k==0 || k==3)!=shoulder) continue;
                                int at=j+k;
                                float scale=shoulder ? 2 : 4.04f;
                                float u=shoulder ? 0 : k-2;
                                float width=shoulder ? (row[at+1].Metres-row[at].Metres).magnitude/scale : 1;
                                cut.Quad(batch,i,row[at-5].Metres,row[at].Metres,row[at+1].Metres,
                                    row[at-4].Metres,u,u+width,distance/scale,end/scale);
                            }
                            distance=end;
                            if(batch.points.Count>=4096) Flush(shoulder); // WORKING_VALUE
                        }
                    }
                    Flush(shoulder);
                }
                Lanes(false);
                PlanJunctions();
                Flush(false);
                Lanes(true);
                preparedContact=new ContactStrip(strips);
                Q10RoadPost(regionId);

                void PlanJunctions()
                {
                    int owner=parts.Count;
                    foreach(var pair in nodes)
                    {
                        var node=pair.Value;
                        if(node.degree<2) continue;
                        // Fill only the uncovered sector on the outside of a bend or junction.
                        var centre=new Vector3(pair.Key.x,node.height,pair.Key.y);
                        Vector3 Rim(int i)
                        {
                            float angle=(i%16)*Mathf.PI/8; // WORKING_VALUE
                            return centre+node.radius*new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                        }
                        for(int k=0;k<16;k++)
                            cut.Quad(batch,owner,centre,Rim(k+1),Rim(k),centre,0,node.radius/4.04f,0,node.radius/4.04f);
                        owner++;
                        if(batch.points.Count>=4096) Flush(false);
                    }
                }
            }
            Phase="RoadContact";
            var contactMesh=contact.PrepareMesh();
            Require(contactMesh);
            yield return null;
            foreach (var step in Cook(contactMesh)) yield return step;
            yield return null;
            contact.Attach(gameObject,Array.Empty<BoxCollider>(),Vector3.zero,0);
            yield return null;
            if (regionId=="podlaskie-090-108")
            {
                var lips=new Geometry();
                foreach (var t in SceneContact.Lips)
                {
                    int i=lips.points.Count;
                    lips.points.Add(new Vector3(1024,t.h,1024-t.x));
                    lips.points.Add(new Vector3(1024,t.h,1024-t.x-t.width));
                    lips.points.Add(new Vector3(1024+t.d,t.dh,1024-t.dx));
                    for(int k=i;k<i+3;k++)
                        lips.uvs.Add(new Vector2(lips.points[k].z,lips.points[k].x)*.5f);
                    lips.indices.Add(i);
                    lips.indices.Add(i+(t.width>0 ? 2 : 1));
                    lips.indices.Add(i+(t.width>0 ? 1 : 2));
                }
                foreach (var step in Solid(lips,gravelMaterial)) yield return step;
            }
            yield return null;
        }
    }
}
