using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Jobs;
using Game.World.Streaming;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.World;
using Unity.Collections;
using UnityEngine;
using static Game.World.Import.MiniJson;

[assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

namespace TileLab
{
    public sealed partial class KtlRoot : MonoBehaviour, IKtlRelease
    {
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
        {
            WorldStreamer.KtlRootFactory = Build;
            WorldStreamer.KtlStages = Stages;
        }

        readonly List<UnityEngine.Object> owned = new();
        ContactStrip contact;
        string tileId;
        int baseCm;
        Prepared heights;
        // TerrainJobs.Writer.Patch uses triangles, including fans along 8/2 m seams.
        // Query at forest texel centres only (odd metres, never at the apex).
        float TrunkHeight(int east,int north)
        {
            int x=east+1024,z=1024-north;
            int p=z/64*32+x/64,d=heights.steps[p];
            int i=x/d*d,j=z/d*d;
            float u=(x-i)/(float)d,v=(z-j)/(float)d;
            float H(int a,int b)=>heights.Node(a/2,b/2)*.01f;
            if (d==2) return (H(i+d,j)+H(i,j+d))*.5f;
            bool top=j>0 && j%64==0 && heights.steps[p-32]<d;
            bool left=i>0 && i%64==0 && heights.steps[p-1]<d;
            bool bottom=j+d<2048 && (j+d)%64==0 && heights.steps[p+32]<d;
            bool right=i+d<2048 && (i+d)%64==0 && heights.steps[p+1]<d;
            // Project the point from the opposite vertex onto the split edge.
            float Fan(int ax,int az,int bx,int bz,float along,float depth,bool split,bool vertical=false)
            {
                float t=along/(1-depth);
                int step=split ? 2 : d;
                int k=Math.Min(d/step-1,(int)(t*d/step));
                int dx=vertical ? 0 : step;
                int dz=step-dx;
                float edge=Mathf.Lerp(H(bx+k*dx,bz+k*dz),H(bx+(k+1)*dx,bz+(k+1)*dz),t*d/step-k);
                return Mathf.Lerp(edge,H(ax,az),depth);
            }
            if ((top && left) || (bottom && right))
            {
                if (u>=v) return top ? Fan(i+d,j+d,i,j,u-v,v,true)
                    : Fan(i,j,i+d,j,v,1-u,true,true);
                return left ? Fan(i+d,j+d,i,j,v-u,u,true,true)
                    : Fan(i,j,i,j+d,u,1-v,true);
            }
            if (u+v<=1) return left ? Fan(i+d,j,i,j,v,u,true,true)
                : Fan(i,j+d,i,j,u,v,top);
            return right ? Fan(i,j+d,i+d,j,u+v-1,1-u,true,true)
                : Fan(i+d,j,i,j+d,u+v-1,1-v,bottom);
        }

        float Height(Vector2 en) => heights.Height(en);

        static void Release(UnityEngine.Object item)
        {
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }

        void IKtlRelease.ReleaseOwned() => OnDestroy();

        void OnDestroy()
        {
            if(neighbourId!=null) UnityEngine.SceneManagement.SceneManager.sceneLoaded-=OnRegionLoaded;
            pendingCollision?.Dispose();
            pendingCollision=null;
            RestoreCollision();
            RestoreLayers();
            contact?.Dispose();
            contact = null;
            foreach (var item in owned) if (item) Release(item);
            owned.Clear();
            ReturnTextures();
        }

        T Own<T>(T item) where T : UnityEngine.Object { owned.Add(item); return item; }

        Material Surface(string label, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("KTL requires URP Lit");
            var mat = Own(new Material(shader) { name=label, color=color, enableInstancing=true });
            mat.mainTexture = Texture2D.whiteTexture;
            mat.SetFloat("_Smoothness",.12f);
            return mat;
        }

        static BinaryReader Section(KtlReader.Tile tile, int type, out int count)
        {
            for (int i=0; i<tile.Info.SectionCount; i++)
            {
                var section = tile[i];
                if (section.Type!=type) continue;
                count = section.Count;
                var raw = new byte[section.RawBytes];
                tile.Read(i,raw);
                return new BinaryReader(new MemoryStream(raw));
            }
            throw new InvalidDataException($"Missing KTL section {type}");
        }

        static void Require(bool ok)
        {
            if (!ok) throw new InvalidDataException("Invalid KTL payload");
        }

        static void End(BinaryReader r) => Require(r.BaseStream.Position==r.BaseStream.Length);
        static int Value(BinaryReader r, bool wide) => wide ? r.ReadInt32() : r.ReadUInt16();
        static string Text(BinaryReader r, int n)
        {
            var bytes = r.ReadBytes(n);
            Require(bytes.Length==n);
            return Encoding.UTF8.GetString(bytes);
        }

        static Dictionary<string,object> Json(BinaryReader r, string magic)
        {
            Require(Text(r,4)==magic);
            return Obj(Parse(Text(r,(int)r.BaseStream.Length-4)));
        }

        // Only managed input survives the worker. No Unity objects or NativeArrays
        // are owned by an abandoned decode.
        sealed class Prepared
        {
            readonly int[] cm = new int[1025*1025];
            readonly bool[] present = new bool[1025*1025];
            public int[] steps, offsets;
            public ushort[] samples;
            public int low, baseCm, edges, houses, instances;
            public double east, north;
            public List<object> axes;
            public BinaryReader buildings, points, cover;
            public int faces;
            public long eastCm,northCm;

            public Prepared(string id, byte[] bytes, CancellationToken stop)
            {
                var tile = new KtlReader.Tile(bytes,2,1,KtlCatalog.Hash(KtlCatalog.Library));
                using var index = Section(tile,7,out int indexes);
                Require(indexes==1 && Str(Json(index,"IDX1")["tile"])==id);
                east=tile.Info.EastCm/100d+1024;
                north=tile.Info.NorthCm/100d+1024;
                baseCm=tile.Info.BaseCm;
                using var terrain = Section(tile,4,out int grids);
                Require(grids==1);
                Terrain(terrain,stop);
                stop.ThrowIfCancellationRequested();
                try
                {
                    cover=Section(tile,3,out faces);
                    eastCm=tile.Info.EastCm;
                    northCm=tile.Info.NorthCm;
                    using var roads=Section(tile,1,out edges);
                    axes=Arr(Json(roads,"GRF1")["edges"]);
                    Require(axes.Count==edges);
                    buildings=Section(tile,2,out houses);
                    points=Section(tile,5,out instances);
                }
                catch
                {
                    ReleaseReaders();
                    throw;
                }
            }

            public void ReleaseReaders()
            {
                cover?.Dispose();
                buildings?.Dispose();
                points?.Dispose();
            }

            // Unique north-to-south nodes, including both faces of each shared border (heights.py).
            void Terrain(BinaryReader r, CancellationToken stop)
            {
                var flags = r.ReadBytes(128);
                Require(flags.Length==128);
                steps = new int[1024];
                offsets = new int[1024];
                int total=0;
                for (int p=0; p<1024; p++)
                {
                    int x=p%32*32, z=p/32*32;
                    int stride=(flags[p/8] & (1<<(p%8)))!=0 ? 1 : 4;
                    for (int j=0; j<=32; j+=stride)
                    for (int i=0; i<=32; i+=stride) present[(z+j)*1025+x+i]=true;
                    if (x==0 || x==992 || z==0 || z==992) stride=1;
                    steps[p]=stride*2;
                    offsets[p]=total;
                    int width=32/stride+1;
                    total+=width*width;
                }
                low=int.MaxValue; int high=int.MinValue;
                for (int k=0; k<cm.Length; k++)
                {
                    if ((k & 16383)==0) stop.ThrowIfCancellationRequested();
                    if (!present[k] && k%1025!=0 && k%1025!=1024 && k/1025!=0 && k/1025!=1024) continue;
                    present[k]=true;
                    int delta=r.ReadUInt16();
                    cm[k]=delta==65535 ? r.ReadInt32() : checked(baseCm+delta);
                    low=Math.Min(low,cm[k]);
                    high=Math.Max(high,cm[k]);
                }
                End(r);
                Require((long)high-low<=65535);
                samples=new ushort[total];
                int next=0;
                for (int p=0; p<1024; p++)
                for (int j=0; j<=32; j+=steps[p]/2)
                for (int i=0; i<=32; i+=steps[p]/2)
                    samples[next++]=(ushort)(Node(p%32*32+i,p/32*32+j)-low);
            }

            public int Node(int x,int z)
            {
                int k=z*1025+x;
                if (present[k]) return cm[k];
                int a=k-x%4-z%4*1025;
                float u=x%4*.25f, v=z%4*.25f;
                return Mathf.RoundToInt(Mathf.Lerp(Mathf.Lerp(cm[a],cm[a+4],u),
                    Mathf.Lerp(cm[a+4100],cm[a+4104],u),v));
            }

            public float Height(Vector2 en)
            {
                float x=Mathf.Clamp((en.x+1024)*.5f,0,1024), z=Mathf.Clamp((1024-en.y)*.5f,0,1024);
                int i=Math.Min(1023,(int)x), j=Math.Min(1023,(int)z);
                return .01f*Mathf.Lerp(Mathf.Lerp(Node(i,j),Node(i+1,j),x-i),
                    Mathf.Lerp(Node(i,j+1),Node(i+1,j+1),x-i),z-j);
            }

        }

        public static GameObject Build(string id, byte[] bytes)
        {
            using var stages=PublishTile(id,new Prepared(id,bytes,default),false);
            while (stages.MoveNext()) if (stages.Current) return stages.Current;
            throw new InvalidDataException();
        }

#if ENABLE_MONO && !UNITY_EDITOR
        // Pay Mono iterator compilation during measured decode, including cold runs.
        static readonly Lazy<bool> compiled=new Lazy<bool>(() => {
            foreach(var type in new[]{typeof(KtlRoot),typeof(PointRenderer)})
            foreach(var nested in type.GetNestedTypes(System.Reflection.BindingFlags.NonPublic))
            {
                if(nested.ContainsGenericParameters || !typeof(System.Collections.IEnumerator).IsAssignableFrom(nested)) continue;
                nested.GetMethod("MoveNext",System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic)?.MethodHandle.GetFunctionPointer();
            }
            return true;
        });
        static void CompilePublishers() => _=compiled.Value;
#endif

        static IEnumerator<GameObject> Stages(string id, byte[] bytes)
        {
            using var stop=new CancellationTokenSource();
            var token=stop.Token;
            // Resolve Unity paths on the main thread. The player bake is plain RGBA.
            string bake=!Application.isEditor && canopy==null
                ? Path.Combine(Vegetation,CanopyFile+".rgba") : null;
            var decode=Task.Run(()=>{
                if(bake!=null && File.Exists(bake))
                    Interlocked.CompareExchange(ref canopy,DecodeCanopy(File.ReadAllBytes(bake)),null);
#if ENABLE_MONO && !UNITY_EDITOR
                CompilePublishers();
#endif
                return new Prepared(id,bytes,token);
            },token);
            bool handedOff=false;
            try
            {
                while (!decode.IsCompleted) yield return null;
                using var stages=PublishTile(id,decode.GetAwaiter().GetResult(),true);
                handedOff=true;
                while (stages.MoveNext()) yield return stages.Current;
            }
            finally
            {
                stop.Cancel();
                if (!handedOff)
                    _=decode.ContinueWith(t=>{
                        if(t.IsCompletedSuccessfully) t.Result.ReleaseReaders();
                        else _=t.Exception;
                    }, TaskScheduler.Default);
            }
        }

        internal static string Phase;
        bool streaming;

        // Publication is sequential per root. Only managed inputs may outlive it.
        Task worker;

        void AfterWorker(Action release)
        {
            var pending=worker;
            if (pending==null) { release(); return; }
            _=pending.ContinueWith(done=>{
                _=done.Exception;
                release();
            },TaskScheduler.Default);
        }

        IEnumerable<int> Prepare(Action work)
        {
            if (!streaming) { work(); yield break; }
            worker=Task.Run(work);
            while (!worker.IsCompleted) yield return 0;
            var completed=worker;
            worker=null;
            completed.GetAwaiter().GetResult();
        }

        static IEnumerator<GameObject> PublishTile(string id,Prepared input,bool staged)
        {
            var go=new GameObject("KTL "+id);
            var owner=go.AddComponent<KtlRoot>();
            go.SetActive(false);
            bool transferred=false;
            try
            {
                var root=go.AddComponent<WorldRegionRoot>();
                root.regionId=id;
                root.anchorX=input.east;
                root.anchorY=input.north;
                owner.tileId=id;
                owner.baseCm=input.baseCm;
                root.anchorZ=input.baseCm/100d;
                owner.streaming=staged;
                owner.heights=input;
                if (staged) yield return null;
                Phase="Terrain";
                foreach (var step in owner.Terrain(input,staged)) yield return step;
                yield return null;
                Phase="Roads";
                foreach (var step in owner.Roads(input.axes)) yield return step;
                yield return null;
                Phase="Buildings";
                foreach (var step in owner.Buildings(input.buildings,input.houses)) yield return step;
                yield return null;
                Phase="Points";
                foreach (var step in owner.Points(input.points,input.instances)) yield return step;
                owner.forest=null;
                owner.water=null;
                owner.heights=null;
                if (!staged) go.SetActive(true);
                else
                {
                    yield return null;
                    Phase="Handoff";
                }
                transferred=true;
                yield return go;
            }
            finally
            {
                owner.AfterWorker(input.ReleaseReaders);
                if (!transferred)
                {
                    owner.OnDestroy();
                    Release(go);
                }
            }
        }

        struct Bake : IJob
        {
            public EntityId meshId;
            public void Execute() => Physics.BakeMesh(meshId,false);
        }

        public Bounds TerrainBounds { get; private set; }

        IEnumerable<GameObject> Terrain(Prepared input,bool staged)
        {
            using var samples=new NativeArray<ushort>(input.samples,Allocator.Persistent);
            using var sizes=new NativeArray<int>(input.steps,Allocator.Persistent);
            using var starts=new NativeArray<int>(input.offsets,Allocator.Persistent);
            var grid=new TerrainJobs.Grid { steps=sizes, offsets=starts, samples=samples,
                columns=32, rows=32, unitsPerMetre=1, northWest=new Vector3(-1024,input.low*.01f,1024) };
            Material material=null;
            if (staged) yield return null;
            Phase="Cover";
            foreach (var item in CoverMaterial(input.cover,input.faces,input.eastCm,input.northCm,input.axes))
            {
                if (item) material=item;
                yield return null;
            }
            Require(material);
            int stride=staged ? 16 : 256; // WORKING_VALUE
            for (int first=0;first<1024;first+=stride)
            {
                Phase="Terrain";
                var mesh=Own(new Mesh { name=first==0 ? "NMT" : "NMT_"+first });
                var data=Mesh.AllocateWritableMeshData(1);
                JobHandle job=default;
                bool applied=false;
                try
                {
                    job=TerrainJobs.Schedule(grid,first,stride,data[0]);
                    JobHandle.ScheduleBatchedJobs();
                    while (staged && !job.IsCompleted) yield return null;
                    job.Complete();
                    double ms=0;
                    TerrainJobs.Publish(data,mesh,ref ms);
                    applied=true;
                    Require(mesh.vertexCount>0);
                    if(northEdge && first==0) Grade(mesh,Matrix4x4.identity,1024);
                    if (staged) yield return null;
                    Phase="Water";
                    foreach (var step in PublishWater(mesh)) yield return step;
                    Phase="Bake";
                    job=new Bake { meshId=mesh.GetEntityId() }.Schedule();
                    JobHandle.ScheduleBatchedJobs();
                    if (staged) yield return null;
                    while (staged && !job.IsCompleted) yield return null;
                }
                finally
                {
                    try { job.Complete(); }
                    finally { if (!applied) data.Dispose(); }
                }
                Phase="Collider";
                var bounds=first==0 ? mesh.bounds : TerrainBounds;
                bounds.Encapsulate(mesh.bounds);
                TerrainBounds=bounds;
                var ground=new GameObject(mesh.name);
                ground.transform.SetParent(transform,false);
                ground.AddComponent<MeshCollider>().sharedMesh=mesh;
                if (staged) yield return null;
                ground.AddComponent<MeshFilter>().sharedMesh=mesh;
                ground.AddComponent<MeshRenderer>().sharedMaterial=material;
                yield return null;
            }
        }

        IEnumerable<GameObject> Solid(Geometry part, Material material)
        {
            if (part.points.Count==0) yield break;
            Publish(part,material);
            yield return null;
            var child=transform.GetChild(transform.childCount-1);
            var mesh=child.GetComponent<MeshFilter>().sharedMesh;
            foreach (var step in Cook(mesh)) yield return step;
            yield return null;
            child.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            yield return null;
        }

        static IEnumerable<GameObject> Cook(Mesh mesh)
        {
            var bake=new Bake { meshId=mesh.GetEntityId() }.Schedule();
            try
            {
                JobHandle.ScheduleBatchedJobs();
                while (!bake.IsCompleted) yield return null;
            }
            finally { bake.Complete(); }
        }

        void Publish(Geometry part, Material material, bool solid=false)
        {
            if (part.points.Count==0) return;
            part.Publish(transform,material,solid);
            Own(transform.GetChild(transform.childCount-1).GetComponent<MeshFilter>().sharedMesh);
        }
    }
}

// Lab-only authored_overrides for the two High neighbours. Never edit imported assets.
namespace TileLab
{
    public sealed partial class KtlRoot
    {
        readonly List<(MeshCollider collider, Mesh original, Mesh copy)> seamCopies=new();

        void RestoreCollision()
        {
            foreach(var entry in seamCopies)
            {
                if(entry.collider && entry.collider.sharedMesh==entry.copy)
                    entry.collider.sharedMesh=entry.original;
                if(entry.copy) Release(entry.copy);
            }
            seamCopies.Clear();
        }

        // DW678 off-road crossing. Shared datum from Q6 High at station 301
        // (116.08625 / 116.074745 EVRF). Blend distances are WORKING_VALUE.
        static readonly Vector4 CrossingGrade=new(-723,116.08f,10,24);
        static void Grade(Mesh mesh,Matrix4x4 toRegion,float edge)
        {
            var points=mesh.vertices;
            var inverse=toRegion.inverse;
            for(int i=0;i<points.Length;i++)
            {
                var p=toRegion.MultiplyPoint3x4(points[i]);
                float distance=Mathf.Max(Mathf.Abs(p.x-CrossingGrade.x),Mathf.Abs(p.z-edge));
                if(distance>=CrossingGrade.w) continue;
                float t=(distance-CrossingGrade.z)/(CrossingGrade.w-CrossingGrade.z);
                p.y=Mathf.Lerp(CrossingGrade.y,p.y,Mathf.SmoothStep(0,1,t));
                points[i]=inverse.MultiplyPoint3x4(p);
            }
            mesh.vertices=points;
            mesh.RecalculateBounds();
        }

        IEnumerable<Material> BindCollision(WorldRegionRoot scene)
        {
            RestoreCollision();
            foreach(var c in scene.GetComponentsInChildren<MeshCollider>(true))
            {
                if(!c || !c.sharedMesh) continue;
                if(northEdge ? c.name!="col_terrain" :
                    c.name!="col_concrete" && c.name!="col_concrete_kerb") continue;
                var matrix=scene.transform.worldToLocalMatrix*c.transform.localToWorldMatrix;
                var bounds=c.sharedMesh.bounds;
                var centre=matrix.MultiplyPoint3x4(bounds.center);
                float radius=bounds.extents.magnitude;
                if(northEdge ? Mathf.Max(Mathf.Abs(centre.x-CrossingGrade.x),Mathf.Abs(centre.z+1024))>radius+CrossingGrade.w :
                    Mathf.Abs(centre.x+1024)>radius+1) continue;
                Phase="SeamCopy";
                var source=c.sharedMesh;
                var copy=Instantiate(source);
                // Register before yielding so cancellation also releases unpublished copies.
                seamCopies.Add((c,source,copy));
                yield return null;
                Phase="SeamGrade";
                if(northEdge) Grade(copy,matrix,-1024);
                else if(!JoinConcrete(copy,matrix,c.name=="col_concrete_kerb"))
                {
                    seamCopies.RemoveAt(seamCopies.Count-1);
                    Release(copy);
                    continue;
                }
                yield return null;
                Phase="SeamCook";
                foreach(var _ in Cook(copy)) yield return null;
                yield return null;
                Phase="SeamAttach";
                if(c && c.sharedMesh==source) c.sharedMesh=copy;
                yield return null;
            }
        }

        // Carry the actual section across a short constant-width collar.
        // Preserve the roof on both sides. A clipped kerb ends on the KTL side.
        static bool JoinConcrete(Mesh mesh,Matrix4x4 matrix,bool kerb)
        {
            const float edge=-1024, half=.15f; // WORKING_VALUE metres
            float cut=kerb ? edge+.1f : edge;
            var inverse=matrix.inverse;
            var vertices=new List<Vector3>(mesh.vertices);
            var triangles=mesh.triangles;
            var output=new List<int>(triangles.Length);
            var polygon=new List<int>(4);
            var corners=new Vector3[3];
            bool changed=false;
            int Add(Vector3 p,float x)
            {
                p.x=x;
                vertices.Add(inverse.MultiplyPoint3x4(p));
                return vertices.Count-1;
            }
            for(int i=0;i<triangles.Length;i+=3)
            {
                int positive=0;
                for(int j=0;j<3;j++)
                {
                    var p=matrix.MultiplyPoint3x4(vertices[triangles[i+j]]);
                    corners[j]=p;
                    if(p.x>=cut) positive++;
                }
                if(positive==0 || positive==3)
                {
                    for(int j=0;j<3;j++) output.Add(triangles[i+j]);
                    continue;
                }
                changed=true;
                for(int side=1;side>=-1;side-=2)
                {
                    if(kerb && side<0) break;
                    polygon.Clear();
                    int enter=-1,exit=-1;
                    for(int j=0;j<3;j++)
                    {
                        var a=corners[j];
                        var b=corners[(j+1)%3];
                        bool inside=(a.x>=cut)==(side>0);
                        if(inside) polygon.Add(triangles[i+j]);
                        if((a.x>=cut)==(b.x>=cut)) continue;
                        var p=Vector3.Lerp(a,b,(cut-a.x)/(b.x-a.x));
                        int index=Add(p,edge+side*half);
                        polygon.Add(index);
                        if(inside) exit=index; else enter=index;
                    }
                    for(int j=2;j<polygon.Count;j++)
                        output.AddRange(new[]{polygon[0],polygon[j-1],polygon[j]});
                    if(side<0) continue;
                    int farEnter=Add(matrix.MultiplyPoint3x4(vertices[enter]),edge-half);
                    int farExit=Add(matrix.MultiplyPoint3x4(vertices[exit]),edge-half);
                    output.AddRange(new[]{enter,exit,farExit,enter,farExit,farEnter});
                }
            }
            if(!changed) return false;
            if(vertices.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(output,0);
            return true;
        }
    }
}
