using System;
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
    public sealed partial class KtlRoot : MonoBehaviour
    {
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() => Game.World.Streaming.WorldStreamer.KtlRootFactory = Build;

        readonly List<UnityEngine.Object> owned = new();
        ContactStrip contact;
        int baseCm;
        int[] cm = new int[1025*1025];
        bool[] present = new bool[1025*1025];

        static void Release(UnityEngine.Object item)
        {
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }

        void OnDestroy()
        {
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

        public static GameObject Build(string id, byte[] bytes)
        {
            var tile = new KtlReader.Tile(bytes,2,1,KtlCatalog.Hash(KtlCatalog.Library));
            using var index = Section(tile,7,out int indexes);
            Require(indexes==1 && Str(Json(index,"IDX1")["tile"])==id);
            var go = new GameObject("KTL "+id);
            var owner = go.AddComponent<KtlRoot>();
            try
            {
                var root = go.AddComponent<WorldRegionRoot>();
                root.regionId=id;
                root.anchorX=tile.Info.EastCm/100d+1024;
                root.anchorY=tile.Info.NorthCm/100d+1024;
                owner.baseCm=tile.Info.BaseCm;
                root.anchorZ=owner.baseCm/100d;
                using var terrain = Section(tile,4,out int grids);
                Require(grids==1);
                using var cover = Section(tile,3,out int faces);
                owner.Terrain(terrain,owner.CoverMaterial(cover,faces,tile.Info.EastCm,tile.Info.NorthCm));
                using var roads = Section(tile,1,out int edges);
                owner.Roads(roads,edges);
                using var buildings = Section(tile,2,out int houses);
                owner.Buildings(buildings,houses);
                using var points = Section(tile,5,out int instances);
                owner.Points(points,instances);
                owner.forest=null;
                owner.treeSteps=null;
                owner.cm=null;
                owner.present=null;
                return go;
            }
            catch
            {
                go.SetActive(false);
                owner.OnDestroy();
                Release(go);
                throw;
            }
        }

        // Unique north-to-south nodes, including both faces of each shared border (heights.py).
        void Terrain(BinaryReader r, Material material)
        {
            var flags = r.ReadBytes(128);
            Require(flags.Length==128);
            var steps = treeSteps = new int[1024];
            var offsets = new int[1024];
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
            int low=int.MaxValue, high=int.MinValue;
            for (int k=0; k<cm.Length; k++)
            {
                if (!present[k] && k%1025!=0 && k%1025!=1024 && k/1025!=0 && k/1025!=1024) continue;
                present[k]=true;
                int delta=r.ReadUInt16();
                cm[k]=delta==65535 ? r.ReadInt32() : checked(baseCm+delta);
                low=Math.Min(low,cm[k]);
                high=Math.Max(high,cm[k]);
            }
            End(r);
            Require((long)high-low<=65535);
            using var storage = new NativeArray<ushort>(total,Allocator.TempJob);
            var samples=storage;
            int next=0;
            for (int p=0; p<1024; p++)
            for (int j=0; j<=32; j+=steps[p]/2)
            for (int i=0; i<=32; i+=steps[p]/2)
                samples[next++]=(ushort)(Node(p%32*32+i,p/32*32+j)-low);
            using var sizes = new NativeArray<int>(steps,Allocator.TempJob);
            using var starts = new NativeArray<int>(offsets,Allocator.TempJob);
            var grid = new TerrainJobs.Grid { steps=sizes, offsets=starts, samples=samples,
                columns=32, rows=32, unitsPerMetre=1, northWest=new Vector3(-1024,low*.01f,1024) };
            // Eight rows per strip bound even an entirely fine grid to 524288 triangles.
            // Each job sees the full grid for edge samples and the normal stencil.

            for (int first=0;first<1024;first+=256)
                PublishStrip(grid,first,material);
        }

        public Bounds TerrainBounds { get; private set; }

        void PublishStrip(TerrainJobs.Grid grid,int first,Material material)
        {
            var mesh=Own(new Mesh { name=first==0 ? "NMT" : "NMT_"+first });
            var data=Mesh.AllocateWritableMeshData(1);
            try { TerrainJobs.Schedule(grid,first,256,data[0]).Complete(); }
            catch { data.Dispose(); throw; }
            double ms=0;
            TerrainJobs.Publish(data,mesh,ref ms);
            Require(mesh.vertexCount>0);
            var bounds=first==0 ? mesh.bounds : TerrainBounds;
            bounds.Encapsulate(mesh.bounds);
            TerrainBounds=bounds;
            var ground=new GameObject(mesh.name);
            ground.transform.SetParent(transform,false);
            ground.AddComponent<MeshCollider>().sharedMesh=mesh;
            ground.AddComponent<MeshFilter>().sharedMesh=mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterial=material;
        }

        int Node(int x,int z)
        {
            int k=z*1025+x;
            if (present[k]) return cm[k];
            int a=k-x%4-z%4*1025;
            float u=x%4*.25f, v=z%4*.25f;
            return Mathf.RoundToInt(Mathf.Lerp(Mathf.Lerp(cm[a],cm[a+4],u),
                Mathf.Lerp(cm[a+4100],cm[a+4104],u),v));
        }

        int[] treeSteps;

        // TerrainJobs.Writer.Patch uses triangles, including fans along 8/2 m seams.
        // Query at forest texel centres only (odd metres, never at the apex).
        float TrunkHeight(int east,int north)
        {
            int x=east+1024,z=1024-north;
            int p=z/64*32+x/64,d=treeSteps[p];
            int i=x/d*d,j=z/d*d;
            float u=(x-i)/(float)d,v=(z-j)/(float)d;
            float H(int a,int b)=>Node(a/2,b/2)*.01f;
            if (d==2) return (H(i+d,j)+H(i,j+d))*.5f;
            bool top=j%64==0 && treeSteps[p-32]<d;
            bool left=i%64==0 && treeSteps[p-1]<d;
            bool bottom=(j+d)%64==0 && treeSteps[p+32]<d;
            bool right=(i+d)%64==0 && treeSteps[p+1]<d;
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

        float Height(Vector2 en)
        {
            float x=Mathf.Clamp((en.x+1024)*.5f,0,1024), z=Mathf.Clamp((1024-en.y)*.5f,0,1024);
            int i=Math.Min(1023,(int)x), j=Math.Min(1023,(int)z);
            return .01f*Mathf.Lerp(Mathf.Lerp(Node(i,j),Node(i+1,j),x-i),
                Mathf.Lerp(Node(i,j+1),Node(i+1,j+1),x-i),z-j);
        }

        void Publish(Geometry part, Material material, bool solid=false)
        {
            if (part.points.Count==0) return;
            part.Publish(transform,material,solid);
            Own(transform.GetChild(transform.childCount-1).GetComponent<MeshFilter>().sharedMesh);
        }
    }
}
