param($d='artifacts/codex-ktl-q5-11-s25')
$ErrorActionPreference='Stop'
$s="$d/check"
$r='game/Assets/_Project/World/Runtime'
Copy-Item "$r/Streaming/KtlReader.cs" $s
$t=Get-Content "$r/Procedural/TerrainJobs.cs"
$root=Get-Content "$s/new/KtlRoot.cs"
$c=Get-Content "$s/new/KtlCover.cs" -Raw
$c=$c.Remove($c.IndexOf('Material CoverMaterial'),$c.IndexOf('void Rasterize')-$c.IndexOf('Material CoverMaterial'))
$c=$c.Remove($c.IndexOf('static Color32[] Canopy()'),$c.IndexOf('static Color32 Crown')-$c.IndexOf('static Color32[] Canopy()')).Replace('? Canopy() : null','? canopy : null')
$c | Set-Content "$s/Cover.cs"
@(
'using System; using UnityEngine; using System.IO; using System.Collections.Generic; using System.Linq;'
$t[8..65]
$t[127..225]
'} }'
'namespace TileLab { public sealed partial class KtlRoot {'
'int baseCm; int[] cm=new int[1025*1025]; bool[] present=new bool[1025*1025];'
$root[53..73]
$root[128..158]
'var samples=new ushort[total];'
$root[161..165]
'var sizes=steps; var starts=offsets;'
$root[168..176]
$root[199..208]
Get-Content "$d/Probe.txt"
) -replace '\[ReadOnly\] ',' ' -replace 'NativeArray<(\w+)>','$1[]' -replace 'struct Writer','public struct Writer' | Set-Content "$s/Driver.cs"
dotnet run --project $s -c Release

