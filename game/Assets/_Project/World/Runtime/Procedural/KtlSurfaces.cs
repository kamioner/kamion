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
            Material roadMaterial=null,gravelMaterial=null;
            foreach(var _ in Q10RoadMaterial("Asphalt",m=>roadMaterial=m)) yield return null;
            foreach(var _ in Q10RoadMaterial("Gravel",m=>gravelMaterial=m)) yield return null;
            var strips=new List<(Geometry mesh,bool gravel)>();
            var parts=new List<(ContactStrip.Point[] profile,float start,bool flat)>();
            var nodes=new Dictionary<Vector2,List<(ContactStrip.Point[] row,int centre,int sign)>>();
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
                        void Note(Vector2 v,int centre,int sign)
                        {
                            if(!nodes.TryGetValue(v,out var list))
                                nodes.Add(v,list=new List<(ContactStrip.Point[],int,int)>());
                            list.Add((profile,centre,sign));
                        }
                        Note(a,2,1);
                        Note(b,profile.Length-3,-1);
                        parts.Add((profile,chain,rows==null && !(regionId=="podlaskie-090-108" && (a.x==1024 || b.x==1024))));
                        chain+=(b-a).magnitude;
                        a=b;
                    }
                    Require(profiles==null || segment==profiles.Count);
                }
                Require(parts.Count>0);
                // Legacy GRF1 arms sample different axes. Intersections of their
                // offset edges need one elevation even across very short cuts.
                var grade=new Q10RoadGrade();
                bool legacy=!edges.Exists(item=>Obj(item).ContainsKey("profiles_delta_cm"));
                if(legacy)
                    foreach(var pair in nodes)
                        if(pair.Value.Count>=3) grade.Add(pair.Key,Height);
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
                    // Disjoint owner spaces across asphalt lanes, asphalt junctions, gravel lanes and gravel junctions.
                    int ownerBase=shoulder ? parts.Count+nodes.Count : 0;
                    for(int i=0;i<parts.Count;i++)
                    {
                        var (row,distance,flat)=parts[i];
                        for(int j=5;j<row.Length;j+=5)
                        {
                            var delta=row[j+2].Metres-row[j-3].Metres;
                            float end=distance+new Vector2(delta.x,delta.z).magnitude;
                            for(int k=0;k<4;k++)
                            {
                                if((k==0 || k==3)!=shoulder) continue;
                                // Legacy rows have one planar crossfall-free carriageway.
                                // Avoid an artificial split on the driving axis.
                                if(flat && k==2) continue;
                                int span=flat && k==1 ? 2 : 1;
                                int at=j+k;
                                float scale=shoulder ? 2 : 4.04f;
                                float u=shoulder ? 0 : k-2;
                                float width=shoulder ? .75f/scale : span;
                                cut.Quad(batch,ownerBase+i,row[at-5].Metres,row[at].Metres,row[at+span].Metres,
                                    row[at-5+span].Metres,u,u+width,distance/scale,end/scale);
                            }
                            distance=end;
                            if(batch.points.Count>=4000) Flush(shoulder); // WORKING_VALUE
                        }
                    }
                    Flush(shoulder);
                }
                Lanes(false);
                PlanJunctions(false);
                Flush(false);
                Lanes(true);
                PlanJunctions(true);
                Flush(true);
                if(legacy)
                    foreach(var strip in strips) grade.Apply(strip.mesh.points,Height);
                preparedContact=new ContactStrip(strips);
                Q10RoadPost(regionId);

                void PlanJunctions(bool shoulder)
                {
                    int owner=shoulder ? 2*parts.Count+nodes.Count : parts.Count;
                    foreach(var node in nodes.Values)
                    {
                        if(node.Count<2) continue;
                        // Connect adjacent outward-facing half profiles. Inside bends
                        // wind downwards and are already covered by the road strips.
                        Vector3 Point(int i,int offset)
                        {
                            var arm=node[i];
                            return arm.row[arm.centre+offset*arm.sign].Metres;
                        }
                        var centre=Point(0,0);
                        if(node.Count>2)
                        {
                            double Angle((ContactStrip.Point[] row,int centre,int sign) arm)
                            {
                                var d=arm.row[arm.centre+arm.sign].Metres-centre;
                                return Math.Atan2(d.z,d.x);
                            }
                            node.Sort((x,y)=>Angle(x).CompareTo(Angle(y)));
                        }
                        for(int i=0;i<node.Count;i++)
                        {
                            int j=(i+1)%node.Count;
                            var a=Point(j,1);
                            var b=Point(i,-1);
                            if(shoulder)
                                cut.Quad(batch,owner,a,Point(j,2),Point(i,-2),b,0,.375f,0,(b-a).magnitude/2);
                            else
                                cut.Quad(batch,owner,centre,a,b,centre,0,(b-a).magnitude/4.04f,0,(a-centre).magnitude/4.04f);
                        }
                        owner++;
                        if(batch.points.Count>=4000) Flush(shoulder);
                    }
                }
            }
            Phase="RoadContact";
            if (streaming)
                foreach (var _ in contact.PrepareMeshStages()) yield return null;
            var contactMesh=contact.PrepareMesh();
            Require(contactMesh);
            yield return null;
            foreach (var step in Cook(contactMesh)) yield return step;
            yield return null;
            if (streaming)
                foreach (var _ in contact.AttachStages(gameObject,Array.Empty<BoxCollider>(),Vector3.zero,0))
                    yield return null;
            else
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
