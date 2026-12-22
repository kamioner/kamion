using UnityEngine;
using static Game.World.Import.MiniJson;
namespace Unity.Jobs { public interface IJob {} }
namespace Unity.Burst { class BurstCompileAttribute:Attribute {} }
namespace Unity.Collections {
    class ReadOnlyAttribute:Attribute {}
    public enum Allocator { Persistent }
    public class NativeArray<T>(T[] data,Allocator alloc):IDisposable {
        public T this[int i]=>data[i];
        public int Length=>data.Length;
        public NativeArray<T> GetSubArray(int i,int n)=>new(data[i..(i+n)],alloc);
        public void Dispose(){}
    }
    public class NativeList<T>:List<T>,IDisposable {
        public NativeList(Allocator alloc){}
        public int Length=>Count;
        public void Dispose(){}
    }
}
namespace UnityEngine {
    public record struct Vector2(float x,float y) {
        public static Vector2 right=>new(1,0);
        public static Vector2 up=>new(0,1);
        public float sqrMagnitude=>Dot(this,this);
        public float magnitude=>MathF.Sqrt(sqrMagnitude);
        public Vector2 normalized=>magnitude>1e-5f ? this/magnitude : default;
        public static float Dot(Vector2 a,Vector2 b)=>a.x*b.x+a.y*b.y;
        public static Vector2 operator +(Vector2 a,Vector2 b)=>new(a.x+b.x,a.y+b.y);
        public static Vector2 operator -(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y);
        public static Vector2 operator *(Vector2 a,float t)=>new(a.x*t,a.y*t);
        public static Vector2 operator /(Vector2 a,float t)=>new(a.x/t,a.y/t);
    }
    public record struct Vector3(float x,float y,float z) {
        public static Vector3 up=>new(0,1,0);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float t)=>new(a.x*t,a.y*t,a.z*t);
    }
    static class Mathf {
        public static float Clamp01(float t)=>Math.Clamp(t,0,1);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
        public static float Floor(float x)=>MathF.Floor(x);
        public static float Abs(float x)=>Math.Abs(x);
        public static int RoundToInt(float x)=>(int)MathF.Round(x);
        public static int FloorToInt(float x)=>(int)MathF.Floor(x);
        public static int CeilToInt(float x)=>(int)MathF.Ceiling(x);
        public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);
        public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
        public static int Max(int x,int y)=>Math.Max(x,y);
        public static int Min(int x,int y)=>Math.Min(x,y);
        public static float Max(float x,float y)=>Math.Max(x,y);
        public static float Min(float x,float y)=>Math.Min(x,y);
    }
    public record struct Color32(byte r,byte g,byte b,byte a);
    public record struct Color(float r,float g,float b){public static Color white=>new(1,1,1);}
    public enum TextureFormat { DXT1 }
    public enum FilterMode { Trilinear }
    static class SystemInfo { public static bool SupportsTextureFormat(TextureFormat f)=>true; }
    public class Texture2D {
        public string name;
        public FilterMode filterMode;
        public Texture2D(int w,int h,TextureFormat f,bool mip){}
        public void LoadRawTextureData(byte[] data){if(data.Length!=174776) throw new Exception();}
        public void Apply(bool a,bool b){}
    }
    public class Material { public string name; public Texture2D mainTexture; public Color color; }
    namespace Rendering { public enum IndexFormat { UInt32 } }
    public class Mesh {
        public Rendering.IndexFormat indexFormat;
        public Vector3[] vertices;
        public Vector2[] uv;
        public void SetVertices(List<Vector3> v)=>vertices=v.ToArray();
        public void SetTriangles(List<int> t,int i){}
        public void SetNormals(List<Vector3> v){}
        public void SetColors(List<Color32> v){}
        public void SetUVs(int i,List<Vector2> v)=>uv=v.ToArray();
        public void RecalculateNormals(){}
        public void RecalculateTangents(){}
    }
    public class MeshFilter {public Mesh sharedMesh;}
    public class MeshRenderer {public Material sharedMaterial;}
    public class MeshCollider:MeshFilter {}
    public class Transform(GameObject go) {
        public List<GameObject> children=new();
        public int childCount=>children.Count;
        public void SetParent(Transform root,bool world)=>root.children.Add(go);
    }
    public class GameObject {
        public Transform transform;
        public string name;
        public GameObject(string n){name=n;transform=new(this);}
        Dictionary<Type,object> components=new();
        public T AddComponent<T>() where T:new(){var t=new T();components.Add(typeof(T),t);return t;}
        public T Get<T>()=>(T)components[typeof(T)];
    }
}
namespace TileLab {
    public partial class KtlRoot {
        Prepared heights;
        int baseCm;
        string Phase;
        string Vegetation="art-source/world/vegetation";
        Transform transform=new(null);
        float Height(Vector2 p)=>heights.Height(p);
        T Own<T>(T obj)=>obj;
        IEnumerable<int> Prepare(Action action){action(); yield break;}
        Material Surface(string label,Color c)=>new(){name=label,color=c};
        int uvBytes;
        void Publish(Geometry part,Material mat)
        {
            uvBytes+=part.uvs.Capacity*8;
            part.Publish(transform,mat,false);
        }
        IEnumerable<GameObject> Solid(Geometry part,Material mat){Publish(part,mat);yield return null;}

        static void Expect<T>(Action action,string label) where T:Exception
        {
            try { action(); }
            catch(T) { Console.WriteLine($"PASS negative: {label} ({typeof(T).Name})"); return; }
            throw new Exception($"Expected {typeof(T).Name}: {label}");
        }

        static void TestDelivery(string tileId,byte[] tileBytes)
        {
            const string src="art-source/world/vegetation";
            string temp=Path.Combine(Path.GetTempPath(),"q10village-delivery-"+Guid.NewGuid().ToString("N"));
            try
            {
                string dest=Path.Combine(temp,"StreamingAssets","KTLVegetation");
                CopyQ10Village(src,dest);
                foreach(string scan in Q10VillageScans)
                {
                    string file=Path.Combine(dest,Q10VillageDir,scan+".bc1");
                    Require(new FileInfo(file).Length==Q10VillageScanBytes);
                }
                Require(new FileInfo(Path.Combine(dest,Q10VillageDir,Q10VillageEntries)).Length>0);
                Console.WriteLine("PASS positive: CopyQ10Village + ValidateQ10Village");

                Expect<DirectoryNotFoundException>(()=>ValidateQ10Village(Path.Combine(temp,"missing")),"missing dir");

                string bad=Path.Combine(temp,"bad");
                CopyQ10Village(src,bad);
                string badDir=Path.Combine(bad,Q10VillageDir);
                File.WriteAllText(Path.Combine(badDir,Q10VillageEntries),"");
                Expect<InvalidDataException>(()=>ValidateQ10Village(bad),"empty entries.csv");

                File.Delete(Path.Combine(badDir,Q10VillageEntries));
                Expect<FileNotFoundException>(()=>ValidateQ10Village(bad),"missing entries.csv");
                Expect<FileNotFoundException>(()=>new KtlRoot{Vegetation=bad}.Run(tileId,tileBytes),"Buildings missing entries.csv");

                File.Copy(Path.Combine(src,Q10VillageDir,Q10VillageEntries),Path.Combine(badDir,Q10VillageEntries),true);
                string brick=Path.Combine(badDir,"red_brick.bc1");
                File.WriteAllBytes(brick,new byte[Q10VillageScanBytes-1]);
                Expect<InvalidDataException>(()=>ValidateQ10Village(bad),"truncated bc1");
                Expect<InvalidDataException>(()=>new KtlRoot{Vegetation=bad}.Run(tileId,tileBytes),"Buildings truncated bc1");

                File.Delete(brick);
                Expect<FileNotFoundException>(()=>ValidateQ10Village(bad),"missing bc1");
                Expect<FileNotFoundException>(()=>new KtlRoot{Vegetation=bad}.Run(tileId,tileBytes),"Buildings missing bc1");
            }
            finally
            {
                if(Directory.Exists(temp)) Directory.Delete(temp,true);
            }
        }

        static void Main(string[] args)
        {
            using var log=new StreamWriter(Path.Combine(args[0],"records.csv"));
            log.WriteLine("tile,id,part,slot,path,child,vertex,object,texture");
            byte[] deliveryTile=null;
            foreach(string tile in new[]{"080-080","082-085","087-063","109-078"})
            {
                string id="podlaskie-"+tile;
                string dir=tile is "080-080" or "109-078" ? "../../../artifacts/codex-ktl-q7-18-s25/final" : "F:/kamion-archiwum/ktl-podlasie";
                byte[] bytes=File.ReadAllBytes(Path.Combine(dir,id+".ktl"));
                if(tile=="080-080") deliveryTile=bytes;
                var first=new KtlRoot().Run(id,bytes);
                var second=new KtlRoot().Run(id,bytes);
                if(!first.SequenceEqual(second)) throw new Exception("return");
                foreach(var row in second) log.WriteLine(row);
            }
            TestDelivery("podlaskie-080-080",deliveryTile);
        }
        List<string> Run(string id,byte[] bytes)
        {
            heights=new Prepared(id,bytes,default);
            baseCm=heights.baseCm;
            foreach(var _ in Buildings(heights.buildings,heights.houses)) {}
            Require(Q10VillageOwners==Q10VillageRecords.Count);
            var gos=transform.children;
            Require(gos.Any(g=>g.name=="Walls") && gos.Any(g=>g.name=="Roofs"));
            var result=new List<string>();
            int paths=0;
            foreach(string row in Q10VillageRecords)
            {
                var f=row.Split(',');
                var obj=gos[int.Parse(f[4])];
                var mesh=obj.Get<MeshFilter>().sharedMesh;
                int v=int.Parse(f[5]);
                Require(mesh.uv.Length==mesh.vertices.Length && v+2<mesh.vertices.Length);
                var tex=obj.Get<MeshRenderer>().sharedMaterial.mainTexture;
                Require(tex.name==(f[2]=="4" ? "raw_plank_wall" : f[2]=="5" ? "red_brick" : "painted_plaster_wall"));
                result.Add($"{id},{row},{obj.name},{tex.name}");
                if(f[3]=="True") paths++;
            }
            var paving=gos.SingleOrDefault(g=>g.name=="Q10VillagePaving");
            if(paths>0)
            {
                var points=paving.Get<MeshFilter>().sharedMesh.vertices;
                Require(points.Length==paths*64);
                var sills=gos.Where(g=>g.Get<MeshRenderer>().sharedMaterial.mainTexture?.name=="red_brick")
                    .SelectMany(g=>g.Get<MeshFilter>().sharedMesh.vertices).ToArray();
                for(int i=0;i<points.Length;i+=64)
                {
                    for(int j=0;j<2;j++)
                    {
                        var v=points[i+j];
                        Require(sills.Any(s=>Math.Abs(s.x-v.x)<.001f && Math.Abs(s.z-v.z)<.001f &&
                            Math.Abs(s.y-v.y)<.001f));
                    }
                    for(int j=i;j<i+60;j+=12)
                    {
                        if(j>i) Require(points[j]==points[j-9] && points[j+1]==points[j-10]);
                        for(int k=0;k<4;k++)
                        {
                            var v=points[j+k];
                            var p=new Vector2(v.x,v.z);
                            float gap=v.y-Q10Ground(p);
                            Require(gap>=-.011f && gap<.21f);
                            // Independent axis clearance with the maximum KTL half width.
                            foreach(var item in heights.axes)
                            {
                                Vector2? prev=null;
                                foreach(var pair in Arr(Obj(item)["coords_cm4"]))
                                {
                                    var xy=Arr(pair);
                                    var b=new Vector2((float)Num(xy[0])/25-1024,(float)Num(xy[1])/25-1024);
                                    if(prev is Vector2 a && a!=b)
                                    {
                                        var d=b-a;
                                        float t=Math.Clamp(Vector2.Dot(p-a,d)/d.sqrMagnitude,0,1);
                                        Require((p-(a+d*t)).magnitude>3.5f+.41f);
                                    }
                                    prev=b;
                                }
                            }
                        }
                    }
                }
            }
            Console.WriteLine($"wall UV capacity {uvBytes} bytes");
            int vertices=gos.Sum(g=>g.Get<MeshFilter>().sharedMesh.vertices.Length);
            Console.WriteLine($"{id} owners={Q10VillageOwners} paths={paths} vertices={vertices}");
            if(id.EndsWith("080-080") || id.EndsWith("082-085"))
            {
                bool south=id.EndsWith("080-080");
                string house=south ? "9d72aa80-3578-11ef-a4e0-480fcf3c9bd7" : "9ea62151-3578-11ef-8442-480fcf3c9bd7";
                Require(result.Any(row=>row.Contains(house+",0,0,True,") && row.EndsWith("painted_plaster_wall")));
                var eye=south ? new Vector2(148.06f,565.17f) : new Vector2(685.60f,-242.97f);
                var target=south ? new Vector2(150.04f,575.16f) : new Vector2(668.24f,-232.88f);
                var verts=paving.Get<MeshFilter>().sharedMesh.vertices;
                bool facing=false;
                for(int i=0;i<verts.Length;i+=64)
                {
                    Vector2 XZ(int j)=>new(verts[i+j].x,verts[i+j].z);
                    var centre=(XZ(0)+XZ(1))*.5f;
                    if((centre-target).magnitude>12 || Vector2.Dot(eye-centre,XZ(3)-XZ(0))<=0) continue;
                    float cosine=Vector2.Dot((centre-eye).normalized,(target-eye).normalized);
                    if(cosine<.90f) continue;
                    Console.WriteLine($"{house} facing entry EN={centre.x},{centre.y} cosine={cosine}");
                    facing=true;
                }
                Require(facing);
            }
            return result;
        }
    }
}
