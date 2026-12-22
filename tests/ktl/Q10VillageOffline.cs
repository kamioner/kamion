using UnityEngine;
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
        string Vegetation=>"art-source/world/vegetation";
        Transform transform=new(null);
        float Height(Vector2 p)=>heights.Height(p);
        T Own<T>(T obj)=>obj;
        IEnumerable<int> Prepare(Action action){action(); yield break;}
        Material Surface(string label,Color c)=>new(){name=label,color=c};
        void Publish(Geometry part,Material mat)=>part.Publish(transform,mat,false);
        IEnumerable<GameObject> Solid(Geometry part,Material mat){Publish(part,mat);yield return null;}

        static void Main(string[] args)
        {
            using var log=new StreamWriter(Path.Combine(args[0],"records.csv"));
            log.WriteLine("tile,id,part,slot,path,child,vertex,object,texture");
            foreach(string tile in new[]{"080-080","082-085","087-063","109-078"})
            {
                string id="podlaskie-"+tile;
                string dir=tile is "080-080" or "109-078" ? "../../../artifacts/codex-ktl-q7-18-s25/final" : "F:/kamion-archiwum/ktl-podlasie";
                byte[] bytes=File.ReadAllBytes(Path.Combine(dir,id+".ktl"));
                var first=new KtlRoot().Run(id,bytes);
                var second=new KtlRoot().Run(id,bytes);
                if(!first.SequenceEqual(second)) throw new Exception("return");
                foreach(var row in second) log.WriteLine(row);
            }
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
            int vertices=gos.Sum(g=>g.Get<MeshFilter>().sharedMesh.vertices.Length);
            Console.WriteLine($"{id} owners={Q10VillageOwners} paths={paths} vertices={vertices}");
            if(id.EndsWith("080-080") || id.EndsWith("082-085")) Require(paths>0);
            return result;
        }
    }
}
