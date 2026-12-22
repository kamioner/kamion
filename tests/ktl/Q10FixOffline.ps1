$ErrorActionPreference='Stop'
$root='game/Assets/_Project/World/Runtime'
$work='artifacts/codex-ktl-q10-01-s25/probe'
New-Item -ItemType Directory -Force $work | Out-Null
foreach($file in 'MiniJson','KtlWaterGeometry','Streaming/KtlReader','Streaming/KtlCatalog','Streaming/KtlForest','Procedural/KtlProvider'){
    Copy-Item "$root/$file.cs" $work
}
foreach($test in 'Bounds','Manifest'){
    Copy-Item "game/Assets/_Project/Tests/EditMode/Q10Fix$test.cs" $work
}
function Select-Fragment($source,$start,$end){
    $i=$source.IndexOf($start)
    $j=$source.IndexOf($end,$i)
    $source.Substring($i,$j-$i)
}
$cover=Get-Content "$root/Procedural/KtlCover.cs" -Raw
($cover.Substring(0,$cover.IndexOf('static Color32[] canopy'))+
 (Select-Fragment $cover 'static Color32 Crown' 'public static float SceneWeight')+
 (Select-Fragment $cover 'sealed class CoverBorder' 'Material seamMaterial')+
 $cover.Substring($cover.IndexOf('static IEnumerable<Material> Rasterize'))) | Set-Content "$work/Cover.cs"
@"
namespace Unity.Jobs { public struct JobHandle { public bool IsCompleted=>true; public void Complete(){} } }
namespace UnityEngine {
    public class Object { public static void Destroy(object item){} }
    public class GameObject { public void SetActive(bool active){} }
    public class Material {}
    public record struct Color32(byte r,byte g,byte b,byte a);
    public record struct Vector3(float x,float y,float z) {
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
    }
}
namespace TileLab {
    using UnityEngine;
    public partial class KtlRoot {
        static void Require(bool ok){ if(!ok) throw new InvalidDataException(); }
        static void End(BinaryReader r)=>Require(r.BaseStream.Position==r.BaseStream.Length);
        static Color32[] Canopy()=>throw new NotSupportedException();
        class KtlMargins {
            public void Add(ulong source,int x,int y,int u,int v)=>throw new NotSupportedException();
            public void Trace()=>throw new NotSupportedException();
            public void Paint(Color32[] pixels,byte[] kinds,List<object> roads)=>throw new NotSupportedException();
        }
    }
}
"@ | Set-Content "$work/Doubles.cs"
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <AssemblyName>TileLab</AssemblyName><TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseSharedCompilation>false</UseSharedCompilation>
    <NuGetAudit>false</NuGetAudit>
    <RestoreSources>$(Resolve-Path $work)</RestoreSources>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1"/>
    <PackageReference Include="NUnit" Version="3.14.0"/>
    <PackageReference Include="NUnit3TestAdapter" Version="4.6.0"/>
  </ItemGroup>
</Project>
"@ | Set-Content "$work/Q10Fix.csproj"
Copy-Item tests/ktl/Q10FixStream.cs $work
$stream=Get-Content "$root/Streaming/WorldStreamer.cs" -Raw
$stream.Substring($stream.LastIndexOf('namespace Game.World.Streaming')) | Set-Content "$work/Frame.cs"
$body=(Select-Fragment $stream 'internal static void ReleaseKtl' 'void StartKtlLoad')+
    (Select-Fragment $stream 'public event System.Action<string,double> KtlReadyTime' 'void OnKtlReady')+
    (Select-Fragment $stream 'void ProgressActivation()' 'Physics.SyncTransforms();')
"using UnityEngine; using Game.World.Streaming; public partial class Q10FixStream {
void OnKtlReady(Tile t,GameObject go)=>throw new Exception();
$body return; } } } }" | Set-Content "$work/Stream.cs"
$doubles=Get-Content "$work/Doubles.cs" -Raw
$offline=Get-Content tests/ktl/Offline.cs -Raw
$unity=(Select-Fragment $offline 'public class Object' 'partial class Probe').Replace(
    'public class WorldRegionRoot {','public class WorldRegionRoot { public GameObject gameObject;').Replace(
    'public bool Ready,','public bool invalid; public bool Ready,').Replace(
    '=> new[] { new T() };','=> new[] { invalid ? (T)(object)new MeshCollider{enabled=false} : new T() };').Replace(
    'static class Time {','static class Time { public static int frameCount=1;')
($doubles.Substring(0,$doubles.IndexOf('public class Object'))+$unity+
 'namespace UnityEngine { '+$doubles.Substring($doubles.IndexOf('public class Material'))) | Set-Content "$work/Doubles.cs"

Copy-Item tests/ktl/Q10FixPublication.cs $work
$env:Q10FIX_VEGETATION=(Resolve-Path art-source/world/vegetation).Path
$geo=Get-Content "$root/Procedural/TileGeometry.cs" -Raw
$points=Get-Content "$root/Procedural/KtlPoints.cs" -Raw
("using UnityEngine; namespace TileLab { public partial class KtlRoot {"+
 (Select-Fragment $points '// Stage 3 exports' $(if ($points.Contains('void PrototypeGeometry')) { 'void PrototypeGeometry' } else { 'Mesh Prototype' }))+"}"+
 (Select-Fragment $geo 'sealed class Geometry' 'public void House')+
 $geo.Substring($geo.IndexOf('public void Publish(Transform'))) | Set-Content "$work/Publish.cs"
(Get-Content "$work/Doubles.cs" -Raw).Replace('class Mesh {','partial class Mesh {').Replace(
 'class GameObject','partial class GameObject').Replace('class Material {}','class Material { public string name; }') | Set-Content "$work/Doubles.cs"

Copy-Item tests/ktl/Q10FixProvider.cs $work
Copy-Item tests/ktl/Q10FixWorker.cs $work
$worker=Get-Content "$root/Procedural/KtlRoot.cs" -Raw
('namespace TileLab { public partial class KtlRoot {'+
 (Select-Fragment $worker 'bool streaming;' 'static IEnumerator<GameObject> PublishTile')+
 '}}') | Set-Content "$work/Worker.cs"

dotnet test "$work/Q10Fix.csproj" --logger 'console;verbosity=normal'
exit $LASTEXITCODE
