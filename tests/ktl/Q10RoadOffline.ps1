$ErrorActionPreference='Stop'
$root='game/Assets/_Project/World/Runtime'
$p="$root/Procedural"
$d='artifacts/codex-ktl-q10-03-s25/probe'
New-Item -ItemType Directory -Force $d | Out-Null
foreach($file in 'MiniJson','Streaming/KtlCatalog','Streaming/KtlReader','Procedural/SceneContact','Procedural/Q10RoadPost','Procedural/Q10RoadCut','Procedural/Q10RoadGrade'){
    Copy-Item "$root/$file.cs" $d
}
function Get-RoadFragment($file,$from,$until) {
    $s=Get-Content "$p/$file.cs" -Raw
    $i=$s.IndexOf($from)
    $s.Substring($i,$s.IndexOf($until,$i)-$i)
}
@'
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
<TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType>
<ImplicitUsings>enable</ImplicitUsings><NoWarn>0649</NoWarn>
</PropertyGroup></Project>
'@ | Set-Content "$d/Q10Road.csproj"
@"
using UnityEngine; using System.Text;
using static Game.World.Import.MiniJson;
namespace UnityEngine {
    public record struct Vector2(float x,float y) {
        public float magnitude=>MathF.Sqrt(x*x+y*y);
        public Vector2 normalized=>new(x/magnitude,y/magnitude);
        public static Vector2 operator -(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y);
        public static Vector2 operator *(Vector2 a,float b)=>new(a.x*b,a.y*b);
        public static Vector2 Lerp(Vector2 a,Vector2 b,float t)=>new(Mathf.Lerp(a.x,b.x,t),Mathf.Lerp(a.y,b.y,t));
    }
    public record struct Vector3(float x,float y,float z) {
        public float magnitude=>MathF.Sqrt(x*x+y*y+z*z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator *(float f,Vector3 a)=>new(a.x*f,a.y*f,a.z*f);
    }
    public struct Color32 {}
    public class Transform { public void SetParent(Transform root,bool world){} }
    public class Material { public string name; }
    public class Mesh {
        public Rendering.IndexFormat indexFormat;
        public static Mesh last;
        public Vector2[] uv;
        public int count;
        public int[] indices;
        public bool tangents;
        public void SetVertices(List<Vector3> v){ count=v.Count;last=this; }
        public void SetTriangles(List<int> t,int submesh)=>indices=t.ToArray();
        public void SetUVs(int channel,List<Vector2> list)=>uv=list.ToArray();
        public void SetNormals(List<Vector3> n){}
        public void RecalculateNormals(){}
        public void SetColors(List<Color32> c){}
        public void RecalculateTangents()=>tangents=true;
    }
    public class MeshFilter { public Mesh sharedMesh; }
    public class MeshCollider { public Mesh sharedMesh; }
    public class MeshRenderer { public Material sharedMaterial; }
    public class GameObject {
        public Transform transform=new();
        public GameObject(string name){}
        public T AddComponent<T>() where T:new()=>new();
    }
    namespace Rendering { public enum IndexFormat { UInt32 } }
    public static class Mathf {
        public const float PI=MathF.PI;
        public static float Sin(float v)=>MathF.Sin(v);
        public static float Cos(float v)=>MathF.Cos(v);
        public static float Abs(float v)=>MathF.Abs(v);
        public static float Min(float x,float y)=>MathF.Min(x,y);
        public static float Max(float x,float y)=>MathF.Max(x,y);
        public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp(t,0,1);
        public static int RoundToInt(float v)=>(int)MathF.Round(v);
        public static int FloorToInt(float v)=>(int)MathF.Floor(v);
        public static int CeilToInt(float v)=>(int)MathF.Ceiling(v);
    }
}
namespace TileLab {
$(Get-RoadFragment RoadJobs 'public static class RoadJobs' '[BurstCompile') }
class KtlMargins { $(Get-RoadFragment KtlMargins 'public static float HalfWidth' 'public void Paint') }
$(Get-RoadFragment TileGeometry 'sealed class Geometry' '// Smooth longitudinal')
$(Get-RoadFragment TileGeometry 'public void Publish' '            colors.Clear();')
            colors.Clear();
        }
    }
class ContactStrip {
$(Get-RoadFragment ContactStrip 'public readonly struct Point' 'public readonly struct Part')
readonly Vector3[] vertices;
readonly int[] triangles;
$(Get-RoadFragment ContactStrip 'internal ContactStrip' 'public ContactStrip')
public Vector3 At(int i)=>vertices[triangles[i]];
}
public sealed partial class KtlRoot {
$(Get-RoadFragment KtlRoot 'static BinaryReader Section' 'public static GameObject Build')
int baseCm;
Prepared heights;
float Height(Vector2 v)=>heights.Height(v);
class Forest { public void Road(float a,float b,float c,float d,float e){} }
Forest forest=new();
static void Main(string[] args) {
    foreach(var id in args) new KtlRoot().Run("podlaskie-"+id);
}
void Run(string regionId) {
    var dir=Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
    heights=new Prepared(regionId,File.ReadAllBytes(Path.Combine(dir,regionId+".ktl")),default);
    baseCm=heights.baseCm;
    var edges=heights.axes;
    long before=GC.GetAllocatedBytesForCurrentThread();
$(Get-RoadFragment KtlSurfaces 'var strips=' 'foreach(var _ in Prepare(PlanRoads))')
$(Get-RoadFragment KtlSurfaces 'void PlanRoads()' 'Phase="RoadContact"')
    PlanRoads();
    if(regionId=="podlaskie-092-089"){
        var points=heights.points;
        Require(points.BaseStream.Position==0);
        // Current Q8 PTS1 fixture: uint64 source key, flags, grid x/z, height.
        points.BaseStream.Position=6822;
        Require(points.ReadUInt64()==13553312488508563772UL && points.ReadByte()==0);
        Require(points.ReadUInt16()==18317 && points.ReadUInt16()==51110);
        Console.WriteLine($"post 18269,51008 -> 18317,51110 height_cm={baseCm+points.ReadUInt16()}");
    }
    long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
    using var file=new BinaryWriter(File.Create("$d/"+regionId+".bin"));
    int count=0,total=0;
    foreach(var (g,shoulder) in strips){
        Require(g.points.Count==g.uvs.Count);
        total+=g.points.Count;
        var expected=g.uvs.ToArray();
        var faces=g.indices.ToArray();
        foreach(var i in g.indices){
            var v=g.points[i];
            Require(v==preparedContact.At(count++));
            file.Write(v.x);file.Write(v.y);file.Write(v.z);file.Write(shoulder?1f:0f);
        }
        g.Publish(new Transform(),new Material {name=shoulder?"Gravel":"Asphalt"},false);
        Require(Mesh.last.count==expected.Length && Mesh.last.uv.SequenceEqual(expected));
        Require(Mesh.last.tangents && Mesh.last.indices.SequenceEqual(faces));
        Require(g.points.Count==0 && g.uvs.Count==0 && g.indices.Count==0);
    }
    using var rowsFile=new BinaryWriter(File.Create("$d/"+regionId+".rows"));
    foreach(var part in parts) {
        rowsFile.Write(part.profile.Length);
        foreach(var q in part.profile){rowsFile.Write(q.E);rowsFile.Write(q.U);rowsFile.Write(q.N);}
    }
    int rows=parts.Sum(p=>p.profile.Length/5);
    Console.WriteLine($"{regionId} rows={rows} segments={parts.Count} baseFaces={(rows-parts.Count)*8} faces={count/3} vertices={total} published={strips.Count} allocated={allocated}");
}
}}
"@ | Set-Content "$d/Program.cs"
dotnet run --project "$d/Q10Road.csproj" -c Release -- 092-089 080-080 109-078 090-108 092-092 092-091 092-090 092-088 092-087
exit $LASTEXITCODE
