$ErrorActionPreference='Stop'
$rid='bialystok-bema'
$ev="artifacts/$rid"
$owner='tile-bialystok-bema-s25'
$env:KAMION_OFFLINE='1'
function Invoke-Generator($name){
  $watch=[Diagnostics.Stopwatch]::StartNew()
  & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B -u @args *> "$ev/$name.log"
  $rc=$LASTEXITCODE
  Add-Content "$ev/times.txt" "$name $($watch.Elapsed.TotalSeconds) s exit=$rc $args"
  Get-Content "$ev/$name.log" -Tail 6
  if($rc){throw $name}
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'heavy'}
try{
  try{Invoke-Generator budgets -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py}catch{Write-Warning $_}
  try{Invoke-Generator report tools/worldgen/qa_report.py --region $rid}catch{Write-Warning $_}
  try{Invoke-Generator top tools/worldgen/qa/junction_topview.py --region $rid --out "$ev/junctions" --px 440}catch{Write-Warning $_}
  try{Invoke-Generator closures tools/worldgen/qa/edge_closures_check.py $rid}catch{Write-Warning $_}
  try{Invoke-Generator obstacles tools/worldgen/qa/route_obstacles.py --tiles $rid --out "$ev/route_obstacles.json"}catch{Write-Warning $_}
  foreach($n in 'dw669-wiadukt','dw669-starosielce','bialystok-antoniuk','bialystok-piaski'){
    if(Test-Path "Data/Regions/$n/roads.graph.json"){
      try{Invoke-Generator "seam-$n" tools/worldgen/qa/seams.py --tiles "$rid,$n" --json "$ev/seam-$n.json" --md "$ev/seam-$n.md"}catch{Write-Warning $_}
    }
  }
  Invoke-Generator gis -m pytest -q tests/gis
}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner}
