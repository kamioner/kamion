$rid='bialystok-bagnowka-sowlany'
$ev="$PWD/artifacts/$rid"
$p="$ev/p"
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
$ErrorActionPreference='Stop'

$env:PYTHONUTF8='1'
function Measure-Gis($name){
 $start=Get-Date
 & $wg -B @args *> "$ev/$name.log"
 "$name rc=$LASTEXITCODE seconds=$(((Get-Date)-$start).TotalSeconds)" | Tee-Object "$ev/times.txt" -Append
 Get-Content "$ev/$name.log" -Tail 3
}
$l='game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/route_links.json'
New-Item -ItemType Directory -Force (Split-Path "$p/$l") | Out-Null
Copy-Item $l "$p/$l"
Copy-Item "Data/Regions/$rid/*authored.json" "$p/Data/Regions/$rid"
Push-Location $p
Measure-Gis report tools/worldgen/qa_report.py --region $rid
Measure-Gis junction tools/worldgen/qa/junction_topview.py --region $rid --out "$ev/junctions"
Measure-Gis closures tools/worldgen/qa/edge_closures_check.py $rid
Measure-Gis obstacles tools/worldgen/qa/route_obstacles.py --tiles $rid --out "$ev/route_obstacles.json"
Pop-Location
Measure-Gis budget -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

