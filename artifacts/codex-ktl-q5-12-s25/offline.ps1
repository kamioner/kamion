param($d='artifacts/codex-ktl-q5-12-s25')
$ErrorActionPreference='Stop'
$s="$d/check-$([guid]::NewGuid().ToString('N'))"
$r='game/Assets/_Project/World/Runtime'
$src="$s/source"
$proc="$src/$r/Procedural"
New-Item -ItemType Directory -Force $proc,"$s/new" | Out-Null
foreach ($name in 'KtlCover','KtlRoot','TerrainJobs','KtlPoints') {
    $lines=git show "764a752299:$r/Procedural/$name.cs"
    [IO.File]::WriteAllText("$PWD/$proc/$name.cs",($lines -join "`n")+"`n")
    if ($LASTEXITCODE) { throw 'Q5-05 source missing' }
}
[IO.File]::WriteAllText("$PWD/$s/water.patch",((git show 'f2eb2178f3:artifacts/codex-ktl-q5-11-s25/water.patch') -join "`n")+"`n")
git apply --directory=$src "$s/water.patch"
if ($LASTEXITCODE) { throw 'water' }
git apply --directory=$src "$d/shore.patch"
if ($LASTEXITCODE) { throw 'shore' }
Copy-Item "$src/game/Assets/_Project/Tests/*" "$s/new" -Recurse
Copy-Item "$proc/Ktl*.cs" "$s/new"
# Instrument only the offline copy. Compare every emitted position with
# the plane of its source triangle, after float conversion and indexing.
$water="$s/new/KtlWater.cs"
$probe=@"
                            triangles.Add(Index(right));
                            var va=ground[indices[k]];
                            var normal=Vector3.Cross(ground[indices[k+1]]-va,ground[indices[k+2]]-va);
                            for(int m=triangles.Count-3;m<triangles.Count;m++)
                            {
                                var delta=vertices[triangles[m]]-va;
                                double gap=delta.y+((double)normal.x*delta.x+(double)normal.z*delta.z)/normal.y;
                                Minimum=Math.Min(Minimum,gap);
                                Maximum=Math.Max(Maximum,gap);
                            }
"@
(Get-Content $water -Raw).Replace('long twiceArea;', 'long twiceArea; public double Minimum=double.PositiveInfinity, Maximum=double.NegativeInfinity;').Replace('                            triangles.Add(Index(right));',$probe) | Set-Content $water
$p=Get-Content "$proc/KtlPoints.cs" -Raw
$p=$p.Substring($p.IndexOf('public int ShoreTreesRemoved'))
$p=$p.Remove($p.IndexOf('var lib='),$p.IndexOf('var runs=')-$p.IndexOf('var lib=')).Insert($p.IndexOf('var lib='),'var names=new string[n]; for(int i=0;i<n;i++) names[i]=Text(r,r.ReadUInt16()); ')
$p=$p.Substring(0,$p.IndexOf('var set=')).Replace('lib.prototypes[id].name','names[id]').Replace('List<PointRenderer.PointRun>','List<int>').Replace('new PointRenderer.PointRun(cell,id,matrices.Count-start,null,high)','matrices.Count-start') -replace 'matrices.Add\(Matrix4x4.TRS.*','matrices.Add(default);'
$p+='Require(runs.Sum()==matrices.Count && runs.All(x=>x>0)); Console.WriteLine($"PTS1 {count} -> {matrices.Count}, removed {ShoreTreesRemoved}"); }'
Copy-Item "$d/check.csproj" $s
Copy-Item "$r/Streaming/KtlReader.cs" $s
$t=Get-Content "$proc/TerrainJobs.cs"
$root=Get-Content "$s/new/KtlRoot.cs"
$c=Get-Content "$s/new/KtlCover.cs" -Raw
$c=$c.Remove($c.IndexOf('Material CoverMaterial'),$c.IndexOf('void Rasterize')-$c.IndexOf('Material CoverMaterial'))
$c=$c.Remove($c.IndexOf('static Color32[] Canopy()'),$c.IndexOf('static Color32 Crown')-$c.IndexOf('static Color32[] Canopy()')).Replace('? Canopy() : null','? canopy : null')
$c.Replace("static Color32[] canopy;","static Color32[] canopy=null;") | Set-Content "$s/Cover.cs"
@(
'using System; using UnityEngine; using System.IO; using System.Collections.Generic; using System.Linq; using System.Text;'
$t[8..65]
$t[127..225]
'} }'
'namespace TileLab { public sealed partial class KtlRoot {'
'int baseCm; int[] cm=new int[1025*1025]; bool[] present=new bool[1025*1025];'
$root[53..80]
$p
$root[128..158]
'var samples=new ushort[total];'
$root[161..165]
'var sizes=steps; var starts=offsets;'
$root[168..176]
$root[199..208]
Get-Content "$d/Probe.txt"
) -replace '\[ReadOnly\] ',' ' -replace 'NativeArray<(\w+)>','$1[]' -replace 'struct Writer','public struct Writer' | Set-Content "$s/Driver.cs"
dotnet run --project $s -c Release
if ($LASTEXITCODE) { throw "Probe failed" }






