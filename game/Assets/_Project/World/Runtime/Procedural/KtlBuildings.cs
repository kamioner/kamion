using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        IEnumerable<GameObject> Buildings(BinaryReader r,int count)
        {
            var batches=new List<Geometry>[8];
            bool populated=false;
            foreach(var _ in Prepare(Plan)) yield return null;
            if(!populated) yield break;
            yield return null;
            Phase="BuildingMeshes";

            // All native scratch stays on one worker. Execute directly because
            // scheduling a Unity job from a pool thread is unsupported.
            void Plan()
            {
                Require(r.ReadInt32()==count);
                var houses=new List<BuildingJobs.House>();
                var rings=new List<BuildingJobs.Ring>();
                var points=new List<Vector2>();
                var rowIndex=new List<int>();
                var plans=new List<BuildingJobs.Row>();
                var cells=new List<BuildingJobs.Opening>();
                for (int i=0; i<count; i++)
                {
                    int flags=r.ReadByte();
                    Require(flags<=3);
                    bool wide=(flags&1)!=0;
                    uint part=r.ReadUInt32();
                    string Field() => Text(r,r.ReadUInt16());
                    string id=Field();
                    Field(); // footprint source
                    string function=Field();
                    string source=Field(); // height source
                    string roof=Field();
                    int mask=r.ReadByte();
                    Require(mask<16 && (mask&2)!=0);
                    float y=(mask&1)!=0 ? checked(baseCm+Value(r,wide))*.01f : 0;
                    float h=Value(r,wide)*.01f;
                    float eave=(mask&4)!=0 ? Value(r,wide)*.01f : 0;
                    float ridge=(mask&8)!=0 ? Value(r,wide)*.01f : 0;
                    int first=rings.Count, n=r.ReadUInt16();
                    Require(n>0 && h>0);
                    for (int j=0;j<n;j++)
                    {
                        int size=r.ReadUInt16();
                        Require(size>=3);
                        rings.Add(new BuildingJobs.Ring { First=points.Count, Count=size });
                        for (int k=0;k<size;k++)
                            points.Add(new Vector2(Value(r,wide)/25f-1024,Value(r,wide)/25f-1024));
                    }
                    while (rowIndex.Count<points.Count) rowIndex.Add(-1);
                    if ((flags&2)!=0) continue; // context belongs to another tile
                    if ((mask&1)==0) y=Height(points[rings[first].First]);
                    var house=new BuildingJobs.House { FirstRing=first,RingCount=n,Ground=y,
                        Eave=y+h,Ridge=y+h,Wall=0,Roof=1 };
                    Village.Plan(ref house,id,part,function,roof,h,eave,ridge,(mask&1)==0 ? float.NaN : y,
                        rings[first],points,Height,rowIndex,plans,cells,source=="bdot10k_storeys");
                    houses.Add(house);
                }
                End(r);
                if (houses.Count==0) return;
                const Allocator alloc=Allocator.Persistent;
                using var buildings=new NativeArray<BuildingJobs.House>(houses.ToArray(),alloc);
                using var contours=new NativeArray<BuildingJobs.Ring>(rings.ToArray(),alloc);
                using var nodes=new NativeArray<Vector2>(points.ToArray(),alloc);
                using var firstRows=new NativeArray<int>(rowIndex.ToArray(),alloc);
                using var rows=new NativeArray<BuildingJobs.Row>(plans.ToArray(),alloc);
                using var openings=new NativeArray<BuildingJobs.Opening>(cells.ToArray(),alloc);
                using var cuts=new NativeList<float>(alloc);
                using var hits=new NativeList<BuildingJobs.Crossing>(alloc);
                using var verts=new NativeList<BuildingJobs.Vertex>(alloc);
                using var tris=new NativeList<BuildingJobs.Triangle>(alloc);
                new BuildingJobs { Houses=buildings,Rings=contours,Points=nodes,FirstRow=firstRows,
                    Rows=rows,Openings=openings,Cuts=cuts,Hits=hits,Vertices=verts,Triangles=tris }.Execute();
                for (int index=0;index<tris.Length;index++)
                {
                    var t=tris[index];
                    // At a ridge cut, distinct elevations can round to the same EN point.
                    if (t.Material==1 || t.Material==7)
                    {
                        Vector3 a=verts[t.A].Position, b=verts[t.B].Position, c=verts[t.C].Position;
                        if ((double)(b.x-a.x)*(c.z-a.z)==(double)(b.z-a.z)*(c.x-a.x)) continue;
                    }
                    // Building triangles own their vertices, so cuts preserve normals and UVs.
                    var chunks=batches[t.Material] ??= new List<Geometry>();
                    if (chunks.Count==0 || chunks[chunks.Count-1].points.Count>=3*1024) // WORKING_VALUE
                        chunks.Add(new Geometry());
                    var g=chunks[chunks.Count-1];
                    Add(t.A); Add(t.B); Add(t.C);
                    void Add(int k) { g.indices.Add(g.points.Count); g.points.Add(verts[k].Position); }
                }
                Require((batches[0] ?? batches[4] ?? batches[5] ?? batches[6])!=null &&
                        (batches[1] ?? batches[7])!=null);
                populated=true;
            }

            var outputs=new List<(Geometry part,Material material,bool solid)>();
            bool wall=false;
            void Emit(int slot,string label,Color color,bool solid=true)
            {
                if (batches[slot]==null) return;
                var material=Surface(label,color);
                foreach (var chunk in batches[slot]) outputs.Add((chunk,material,solid));
            }
            // Preserve the first wall and roof names used by streaming probes.
            void Wall(int slot,string label,Color color)
            {
                if (batches[slot]==null) return;
                Emit(slot,wall ? label : "Walls",color);
                wall=true;
            }
            Wall(0,"Render",new Color(.72f,.67f,.57f));
            Wall(4,"Timber",new Color(.45f,.34f,.26f));
            Wall(5,"Masonry",new Color(.56f,.54f,.49f));
            Wall(6,"Lime",new Color(.77f,.76f,.69f));
            Emit(1,"Roofs",new Color(.39f,.29f,.25f),false);
            Emit(7,batches[1]==null ? "Roofs" : "Slate",new Color(.32f,.34f,.35f),false);
            Emit(2,"Glazing",new Color(.19f,.24f,.26f));
            Emit(3,"Doors",new Color(.27f,.23f,.18f));
            foreach (var item in outputs)
            {
                if (item.solid)
                {
                    foreach (var step in Solid(item.part,item.material)) yield return step;
                }
                else
                {
                    Publish(item.part,item.material);
                    yield return null;
                }
            }
        }
    }
}
