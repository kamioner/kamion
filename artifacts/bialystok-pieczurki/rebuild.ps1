$rid='bialystok-pieczurki'
$owner="tile-$rid-s25"
$ev=$PSScriptRoot
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
$env:PYTHONUTF8='1'
function Measure-Gis($name) {
 $watch=[Diagnostics.Stopwatch]::StartNew()
 & $wg -B @args *> "$ev/$name.log"
 "$name exit=$LASTEXITCODE seconds=$($watch.Elapsed.TotalSeconds) wgpy.cmd $args" | Tee-Object "$ev/results.txt" -Append
 Get-Content "$ev/$name.log" -Tail 2
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'heavy'}
try {
 Measure-Gis check-route "$ev/local/tools/worldgen/roads/build_world.py" --region $rid --check-route
 if($LASTEXITCODE){throw 'route'}
 Measure-Gis build_world -u "$ev/local/tools/worldgen/roads/build_world.py" --region $rid --context --refresh-restrictions
 if($LASTEXITCODE){throw 'world'}
 Measure-Gis export-route "$ev/local/scripts/export-route.py" --region $rid
 if($LASTEXITCODE){throw 'export'}
 Measure-Gis budgets -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
 Push-Location "$ev/local"
 Measure-Gis report tools/worldgen/qa_report.py --region $rid
 Measure-Gis obstacles tools/worldgen/qa/route_obstacles.py --tiles $rid --out "$ev/route_obstacles.json"
 Measure-Gis closures tools/worldgen/qa/edge_closures_check.py $rid
 Measure-Gis junctions tools/worldgen/qa/junction_topview.py --region $rid --out "$ev/junctions"
 foreach($n in 'bialystok-bojary','bialystok-bagnowka','bialystok-skorupy','bialystok-pieczurki-grabowka'){
 if(Test-Path "Data/Regions/$n/roads.graph.json"){Measure-Gis "seam-$n" tools/worldgen/qa/seams.py --tiles "$rid,$n" --json "$ev/seam-$n.json" --md "$ev/seam-$n.md"}
 }
 Measure-Gis gis-final -m pytest -q tests/gis --tb=short --continue-on-collection-errors
}finally{
 Pop-Location
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}

