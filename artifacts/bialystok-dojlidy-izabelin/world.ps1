$rid='bialystok-dojlidy-izabelin'
$owner="tile-$rid-s25"
$a="artifacts/$rid"
$x="$a/offline"
$env:KAMION_OFFLINE='1'
$w='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
function Invoke-MeasureTile($log){
 "$([datetime]::Now.ToString('s')) $args" | Add-Content "$a/run.txt"
 & $w @args *> "$a/$log.log"
 $rc=$LASTEXITCODE
 "$([datetime]::Now.ToString('s')) $log exit=$rc" | Tee-Object "$a/run.txt" -Append
 Get-Content "$a/$log.log" -Tail 4
 if($rc -and $log -in 'check','world'){throw $log}
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'heavy'}
try{
 $wg="$x/tools/worldgen"
 Invoke-MeasureTile check "$wg/roads/build_world.py" --region $rid --check-route
 Invoke-MeasureTile world "$wg/roads/build_world.py" --region $rid --context --refresh-restrictions
 Invoke-MeasureTile export "$x/scripts/export-route.py" --region $rid
 Invoke-MeasureTile qa "$wg/qa_report.py" --region $rid
 Invoke-MeasureTile edges "$wg/qa/edge_closures_check.py" $rid
 Invoke-MeasureTile obstacles "$wg/qa/route_obstacles.py" --tiles $rid --out "$a/route_obstacles.json"
 Invoke-MeasureTile seams "$wg/qa/seams.py" --tiles "$rid,bialystok-dojlidy" --json "$a/north.json" --md "$a/north.md"
 Invoke-MeasureTile views "$wg/qa/junction_topview.py" --region $rid --out "$a/junctions"
}finally{
 Invoke-MeasureTile budgets -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
