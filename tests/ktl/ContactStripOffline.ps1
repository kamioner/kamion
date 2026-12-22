$ErrorActionPreference='Stop'
$root='game/Assets/_Project/World/Runtime'
$p="$root/Procedural"
$d='artifacts/grok-woda-szew-s25/contact-offline'
New-Item -ItemType Directory -Force $d | Out-Null
$src=Get-Content "$p/ContactStrip.cs" -Raw
if ($src -match 'ApplyAndDisposeWritableMeshData') { throw 'ContactStrip still applies the whole mesh in one step' }
if ($src -notmatch 'SetVertexBufferData') { throw 'ContactStrip missing ranged SetVertexBufferData' }
if ($src -notmatch 'SetIndexBufferData') { throw 'ContactStrip missing ranged SetIndexBufferData' }
if ($src -notmatch 'AttachStages') { throw 'ContactStrip missing AttachStages' }
if ($src -notmatch 'const int VertexChunk = 8192') { throw 'VertexChunk changed; update this probe' }
if ($src -notmatch 'const int IndexChunk = 16384') { throw 'IndexChunk changed; update this probe' }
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
'@ | Set-Content "$d/ContactStripOffline.csproj"
@"
using UnityEngine; using System.Text; using System.Diagnostics;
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
        public static Vector3 Min(Vector3 a,Vector3 b)=>new(MathF.Min(a.x,b.x),MathF.Min(a.y,b.y),MathF.Min(a.z,b.z));
        public static Vector3 Max(Vector3 a,Vector3 b)=>new(MathF.Max(a.x,b.x),MathF.Max(a.y,b.y),MathF.Max(a.z,b.z));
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
internal Vector3[] vertices;
internal int[] triangles;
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
const int VertexChunk=8192;
const int IndexChunk=16384;
const double LimitMs=4;
static void Main(string[] args) {
    foreach(var id in args) new KtlRoot().Run("podlaskie-"+id);
    Console.WriteLine("ALL ContactStrip offline checks PASSED");
}
void Run(string regionId) {
    var dir=Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
    heights=new Prepared(regionId,File.ReadAllBytes(Path.Combine(dir,regionId+".ktl")),default);
    baseCm=heights.baseCm;
    var edges=heights.axes;
$(Get-RoadFragment KtlSurfaces 'var strips=' 'foreach(var _ in Prepare(PlanRoads))')
$(Get-RoadFragment KtlSurfaces 'void PlanRoads()' 'Phase="RoadContact"')
    PlanRoads();
    var vertices=preparedContact.vertices;
    var triangles=preparedContact.triangles;
    Require(vertices.Length>0 && triangles.Length>0);
    var scratchV=new Vector3[VertexChunk];
    var scratchI=new int[IndexChunk];
    double MeasureVertices(out double maxMs){
        maxMs=0;
        var low=vertices[0]; var high=vertices[0];
        for(int offset=0;offset<vertices.Length;offset+=VertexChunk){
            int count=Math.Min(VertexChunk,vertices.Length-offset);
            long t0=Stopwatch.GetTimestamp();
            Array.Copy(vertices,offset,scratchV,0,count);
            int end=offset+count;
            for(int i=offset;i<end;i++){ low=Vector3.Min(low,vertices[i]); high=Vector3.Max(high,vertices[i]); }
            double ms=(Stopwatch.GetTimestamp()-t0)*1000d/Stopwatch.Frequency;
            if(ms>maxMs) maxMs=ms;
        }
        return maxMs;
    }
    double MeasureIndices(out double maxMs){
        maxMs=0;
        for(int offset=0;offset<triangles.Length;offset+=IndexChunk){
            int count=Math.Min(IndexChunk,triangles.Length-offset);
            long t0=Stopwatch.GetTimestamp();
            Array.Copy(triangles,offset,scratchI,0,count);
            double ms=(Stopwatch.GetTimestamp()-t0)*1000d/Stopwatch.Frequency;
            if(ms>maxMs) maxMs=ms;
        }
        return maxMs;
    }
    // Three warmup passes: the first timed chunk is otherwise a JIT/page-fault outlier.
    for(int warm=0;warm<3;warm++){ MeasureVertices(out _); MeasureIndices(out _); }
    double maxVertexMs=0,maxIndexMs=0;
    for(int pass=0;pass<7;pass++){
        MeasureVertices(out double vMs); if(vMs>maxVertexMs) maxVertexMs=vMs;
        MeasureIndices(out double iMs); if(iMs>maxIndexMs) maxIndexMs=iMs;
    }
    var allV=new Vector3[vertices.Length];
    var allI=new int[triangles.Length];
    Array.Copy(vertices,allV,vertices.Length);
    Array.Copy(triangles,allI,triangles.Length);
    long f0=Stopwatch.GetTimestamp();
    Array.Copy(vertices,allV,vertices.Length);
    double fullVertexMs=(Stopwatch.GetTimestamp()-f0)*1000d/Stopwatch.Frequency;
    f0=Stopwatch.GetTimestamp();
    Array.Copy(triangles,allI,triangles.Length);
    double fullIndexMs=(Stopwatch.GetTimestamp()-f0)*1000d/Stopwatch.Frequency;
    int vSteps=(vertices.Length+VertexChunk-1)/VertexChunk;
    int iSteps=(triangles.Length+IndexChunk-1)/IndexChunk;
    Console.WriteLine($"{regionId} verts={vertices.Length} indices={triangles.Length} vSteps={vSteps} iSteps={iSteps} maxVertexChunkMs={maxVertexMs:F3} maxIndexChunkMs={maxIndexMs:F3} fullVertexCopyMs={fullVertexMs:F3} fullIndexCopyMs={fullIndexMs:F3}");
    if(maxVertexMs>LimitMs || maxIndexMs>LimitMs)
        throw new InvalidOperationException($"{regionId} C# chunk copy exceeded {LimitMs} ms");
}
}}
"@ | Set-Content "$d/Program.cs"
dotnet run --project "$d/ContactStripOffline.csproj" -c Release -- 092-090 092-091 121-090 080-080 109-078
exit $LASTEXITCODE
