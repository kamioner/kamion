$rid='bialystok-starosielce-zachod'
$a="artifacts/$rid"
$owner="tile-$rid-s25"
$env:KAMION_OFFLINE=1
$env:PYTHONUTF8=1
function Invoke-TileCheck($label, [string[]]$paramsList){
 $t=[Diagnostics.Stopwatch]::StartNew()
 & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B @paramsList *> "$a/$label.log"
 "$label exit=$LASTEXITCODE seconds=$($t.Elapsed.TotalSeconds) $paramsList" | Tee-Object "$a/checks.txt" -Append
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'heavy'}
try {
 Invoke-TileCheck budgets @('-m','pytest','-p','no:cacheprovider','-q','tests/gis/test_budget_0221.py','tests/gis/test_typology_0238.py','tests/gis/test_world_v31.py','tests/gis/test_hero_bridge.py')
 Invoke-TileCheck map @("$a/map.py",'--region',$rid)
 Invoke-TileCheck junctions @('tools/worldgen/qa/junction_topview.py','--region',$rid,'--out',"$a/junctions")
 Invoke-TileCheck edges @('tools/worldgen/qa/edge_closures_check.py',$rid)
 Invoke-TileCheck obstacles @('tools/worldgen/qa/route_obstacles.py','--tiles',$rid,'--out',"$a/route_obstacles.json")
 foreach($n in 'dw669-starosielce','bialystok-porosly','bialystok-starosielce-klepacze'){
 if(Test-Path "Data/Regions/$n/roads.graph.json"){
 Invoke-TileCheck "seam-$n" @('tools/worldgen/qa/seams.py','--tiles',"$rid,$n",'--json',"$a/seam-$n.json",'--md',"$a/seam-$n.md")
 }}
 Invoke-TileCheck gis @('-m','pytest','-p','no:cacheprovider','-q','tests/gis/test_seams_0224.py','tests/gis/test_seam_taper_0275.py','tests/gis/test_route_connectivity.py','tests/gis/test_effective_graph_readers.py')
} finally {pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner}
