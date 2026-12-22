using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
#if UNITY_EDITOR
        public readonly List<string> Q10VillageRecords=new();
        public int Q10VillageOwners;
#endif
        IEnumerable<GameObject> Buildings(BinaryReader r,int count)
        {
            var batches=new List<Geometry>[8];
            bool populated=false;
            var folder=Path.Combine(Vegetation,Q10VillageDir);
            var scans=new byte[3][];
            var paving=new Geometry();
#if UNITY_EDITOR
            var audit=new List<(string id,uint part,int slot,bool path,Geometry chunk,int vertex)>();
#endif
            foreach(var _ in Prepare(Plan)) yield return null;
            if(!populated) yield break;
            yield return null;
            Phase="BuildingMeshes";

            // All native scratch stays on one worker. Execute directly because
            // scheduling a Unity job from a pool thread is unsupported.
            void Plan()
            {
                Require(r.ReadInt32()==count);
                if (count==0) { End(r); return; }
                var entries=new Dictionary<(string,uint,int),string[]>();
                string file=Path.Combine(folder,Q10VillageEntries);
                if(!File.Exists(file))
                    throw new FileNotFoundException($"Missing {Q10VillageDir} entries file: {file}",file);
                foreach(var line in File.ReadLines(file))
                {
                    var e=line.Split(',');
                    entries.Add((e[0],uint.Parse(e[1]),int.Parse(e[2])),e);
                }
                if(entries.Count==0)
                    throw new InvalidDataException($"Empty {Q10VillageDir} entries file: {file}");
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
                    bool path=entries.TryGetValue((id,part,Village.Variant(id,part)),out var entry) &&
                        Q10Approach(entry,house,rings[first],points,rowIndex,plans,cells,paving);
#if UNITY_EDITOR
                    audit.Add((id,part,house.Wall,path,null,-1));
#endif
                    houses.Add(house);
                }
                End(r);
#if UNITY_EDITOR
                Q10VillageOwners=houses.Count;
#endif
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
                // Reuse native output per record, preserving order and bounding scratch.
                for(int h=0;h<houses.Count;h++)
                {
                    verts.Clear();
                    tris.Clear();
                    new BuildingJobs { Houses=buildings.GetSubArray(h,1),Rings=contours,Points=nodes,FirstRow=firstRows,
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
#if UNITY_EDITOR
                        var record=audit[h];
                        if(record.chunk==null && t.Material==record.slot)
                        {
                            record.chunk=g;
                            record.vertex=g.points.Count;
                            audit[h]=record;
                        }
#endif
                        int scan=Q10Scan(t.Material);
                        Add(t.A); Add(t.B); Add(t.C);
                        void Add(int k)
                        {
                            g.indices.Add(g.points.Count);
                            g.points.Add(verts[k].Position);
                            if(scan>=0) g.uvs.Add(verts[k].UV/Q10Repeat(scan));
                        }
                    }
                }
                for(int slot=0;slot<batches.Length;slot++)
                {
                    int scan=Q10Scan(slot);
                    if(scan<0 || batches[slot]==null || scans[scan]!=null) continue;
                    string path=Path.Combine(folder,Q10VillageScans[scan]+".bc1");
                    if(!File.Exists(path))
                        throw new FileNotFoundException($"Missing {Q10VillageDir} scan file: {path}",path);
                    var bytes=File.ReadAllBytes(path);
                    if(bytes.Length!=Q10VillageScanBytes)
                        throw new InvalidDataException($"Invalid {Q10VillageDir} scan size ({bytes.Length} != {Q10VillageScanBytes}): {path}");
                    scans[scan]=bytes;
                }
                Require((batches[0] ?? batches[4] ?? batches[5] ?? batches[6])!=null &&
                        (batches[1] ?? batches[7])!=null);
                populated=true;
            }

            var outputs=new List<(Geometry part,Material material,bool solid)>();
            var textures=new Texture2D[3];
            bool wall=false;
            void Emit(int slot,string label,Color color,bool solid=true)
            {
                if (batches[slot]==null) return;
                var material=Surface(label,color);
                int scan=Q10Scan(slot);
                if(scan>=0 && scans[scan]?.Length==Q10VillageScanBytes && SystemInfo.SupportsTextureFormat(TextureFormat.DXT1))
                {
                    if(textures[scan]==null)
                    {
                        var tex=Own(new Texture2D(512,512,TextureFormat.DXT1,true)
                            { name=Q10VillageScans[scan],filterMode=FilterMode.Trilinear });
                        tex.LoadRawTextureData(scans[scan]);
                        tex.Apply(false,true);
                        textures[scan]=tex;
                    }
                    material.mainTexture=textures[scan];
                    material.color=slot==0 ? new Color(.95f,.89f,.78f) : Color.white;
                }
                if(scan>=0 && !wall) material.name="Walls";
                foreach (var chunk in batches[slot]) outputs.Add((chunk,material,solid));
            }
            // Preserve the first wall and roof names used by streaming probes.
            void Wall(int slot,string label,Color color)
            {
                if (batches[slot]==null) return;
                Emit(slot,label,color);
                wall=true;
            }
            Wall(0,"Render",new Color(.72f,.67f,.57f));
            yield return null;
            Wall(4,"Timber",new Color(.45f,.34f,.26f));
            yield return null;
            Wall(5,"Masonry",new Color(.56f,.54f,.49f));
            yield return null;
            Wall(6,"Lime",new Color(.77f,.76f,.69f));
            Emit(1,"Roofs",new Color(.39f,.29f,.25f),false);
            Emit(7,batches[1]==null ? "Roofs" : "Slate",new Color(.32f,.34f,.35f),false);
            Emit(2,"Glazing",new Color(.19f,.24f,.26f));
            Emit(3,"Doors",new Color(.27f,.23f,.18f));
            System.Array.Clear(scans,0,scans.Length);
            if(paving.points.Count>0)
                outputs.Add((paving,Surface("Q10VillagePaving",new Color(.53f,.49f,.42f)),false));
            foreach (var item in outputs)
            {
#if UNITY_EDITOR
                int child=transform.childCount;
                foreach(var record in audit)
                    if(record.chunk==item.part)
                        Q10VillageRecords.Add($"{record.id},{record.part},{record.slot},{record.path},{child},{record.vertex}");
#endif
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
