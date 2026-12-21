$ErrorActionPreference='Stop'
$d='game/Assets/_Project/World/Runtime'
$out="$PSScriptRoot/check"
New-Item $out -ItemType Directory -Force | Out-Null
Copy-Item "$d/Streaming/KtlReader.cs","$d/Procedural/Village*.cs","$d/Procedural/BuildingJobs.cs" $out
Copy-Item "$PSScriptRoot/Probe.txt" "$out/Program.cs"
'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings></PropertyGroup><ItemGroup><Reference Include="UnityEngine.CoreModule"><HintPath>C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data/Managed/UnityEngine/UnityEngine.CoreModule.dll</HintPath></Reference></ItemGroup></Project>' | Set-Content "$out/probe.csproj"
$r=Get-Content "$d/Procedural/KtlRoot.cs" -Raw
function Get-Slice($s,$start,$end) {
    $i=$s.IndexOf($start)
    $s.Substring($i,$s.IndexOf($end,$i)-$i)
}
$common='using UnityEngine; using Unity.Collections; using Unity.Jobs; using System.Text; namespace TileLab { public partial class KtlRoot { int baseCm; int[] cm=new int[1025*1025]; bool[] present=new bool[1025*1025];'
$common+=Get-Slice $r 'static BinaryReader Section' 'static Dictionary'
$common+=Get-Slice $r 'void Terrain(' 'using var storage'
$common+='}'
$common+=Get-Slice $r 'int Node(' 'void Publish('
foreach ($version in 'before','after') {
    $s=if ($version -eq 'before') {(git show "34560b196c:$d/Procedural/KtlSurfaces.cs") -join "`n"} else {Get-Content "$d/Procedural/KtlSurfaces.cs" -Raw}
    $s=Get-Slice $s 'void Buildings(' '// GRF1'
    $s=$s.Replace('houses.Add(house);','houses.Add(house); Trace(id,part,function,house,rings[first],points);')
    ($common+$s+'}}') | Set-Content "$out/Root.cs"
    dotnet run --project $out -p:NoWarn=0436 -- $out $version | Tee-Object "$PSScriptRoot/$version.txt"
    if ($LASTEXITCODE) {throw $version}
}
