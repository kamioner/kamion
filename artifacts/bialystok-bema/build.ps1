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
  Invoke-Generator check tools/worldgen/roads/build_world.py --region $rid --check-route
  Invoke-Generator build_world tools/worldgen/roads/build_world.py --region $rid --context --refresh-restrictions
  Invoke-Generator export scripts/export-route.py --region $rid
}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner}
