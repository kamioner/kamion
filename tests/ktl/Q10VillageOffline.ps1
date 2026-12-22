$ErrorActionPreference='Stop'
$root='game/Assets/_Project/World/Runtime'
$work='artifacts/codex-ktl-q10-04-s25/probe'
New-Item -ItemType Directory -Force $work | Out-Null
foreach($file in 'MiniJson','Streaming/KtlCatalog','Streaming/KtlReader','Procedural/Village','Procedural/VillageModules','Procedural/BuildingJobs','Procedural/KtlBuildings','Procedural/Q10Village'){
    Copy-Item "$root/$file.cs" $work
}
Copy-Item tests/ktl/Q10VillageOffline.cs $work
function Select-Fragment($source,$start,$end){
    $i=$source.IndexOf($start)
    $source.Substring($i,$source.IndexOf($end,$i)-$i)
}
$owner=Get-Content "$root/Procedural/KtlRoot.cs" -Raw
$geo=Get-Content "$root/Procedural/TileGeometry.cs" -Raw
$margins=Get-Content "$root/Procedural/KtlMargins.cs" -Raw
("using UnityEngine; using System.Text; using static Game.World.Import.MiniJson;
namespace TileLab { public class KtlMargins {"+
(Select-Fragment $margins 'public static float HalfWidth' 'public void Paint')+
"} public partial class KtlRoot {"+
(Select-Fragment $owner 'static BinaryReader Section' 'public static GameObject Build')+"}"+
(Select-Fragment $geo 'sealed class Geometry' 'public void House')+
$geo.Substring($geo.IndexOf('public void Publish(Transform'))) | Set-Content "$work/Fragments.cs"
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <DefineConstants>UNITY_EDITOR</DefineConstants>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseSharedCompilation>false</UseSharedCompilation>
    <RestoreSources>.</RestoreSources>
  </PropertyGroup>
</Project>
"@ | Set-Content "$work/Probe.csproj"
dotnet run --project "$work/Probe.csproj" -- $work
exit $LASTEXITCODE
