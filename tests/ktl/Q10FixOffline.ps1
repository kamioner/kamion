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
    <TargetFramework>net10.0</TargetFramework>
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
dotnet test "$work/Q10Fix.csproj" --logger 'console;verbosity=normal'
exit $LASTEXITCODE

