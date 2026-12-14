$ErrorActionPreference='Stop'
$a=$PSScriptRoot
$u="$a/u"
$r='bialystok-sienkiewicza'
$env:PYTHONIOENCODING='utf-8'
$env:KAMION_ARTIFACTS_DIR="$u/artifacts"
$w='C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
New-Item -ItemType Directory -Force "$u/scripts" | Out-Null
if(!(Test-Path "$u/Data")){New-Item -ItemType Junction -Path "$u/Data" -Target "$a/b/Data" | Out-Null}
foreach($d in 'tools/worldgen','game/ProjectSettings','game/Packages','game/Assets','art-source'){
 robocopy $d "$u/$d" /E /XJ /XD _Generated .venv __pycache__ /R:1 /W:1 /NFL /NDL /NJH /NJS
 if($LASTEXITCODE -gt 7){throw "copy $d"}
}
Copy-Item scripts/cab-lod0.ps1,scripts/env.ps1,scripts/visual-qa.ps1 "$u/scripts"
(Get-Content scripts/import-region.ps1 -Raw).Replace("& uv run --project (Join-Path `$RepoRoot 'tools/worldgen') python","& '$w'").Replace("& uv run --project (Join-Path `$RepoRoot 'tools/worldgen')","& '$w'") | Set-Content "$u/scripts/import-region.ps1"
$t=Split-Path $a -Leaf
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $t
if($LASTEXITCODE){throw 'slot'}
try{
 & $w -m pytest -q tests/gis/test_bialystok_full.py tests/gis/test_bialystok_seams_s25.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py *> "$a/gis.log"
 Get-Content "$a/gis.log" -Tail 6
 & $w tools/worldgen/qa/edge_closures_check.py $r *> "$a/edges.log"
 pwsh "$u/scripts/import-region.ps1" -Region $r -BuildTarget Win64 -MaterialTier High *> "$a/import.log"
 $result=$LASTEXITCODE
 Get-Content "$a/import.log" -Tail 12
 if($result){throw "import Win64 exit $result"}
}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $t}
