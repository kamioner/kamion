$rid='bialystok-bagnowka-sowlany'
$ev="$PWD/artifacts/$rid"
$p="$ev/p"
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
$ErrorActionPreference='Stop'

$owner="tile-$rid-s25"
function Run-Wg {
 $start=Get-Date
 & $wg -B -u @args
 "$start $args rc=$LASTEXITCODE seconds=$(((Get-Date)-$start).TotalSeconds)" | Add-Content "$ev/times.txt"
 if ($LASTEXITCODE){throw "$args"}
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'slot'}
try {
 Push-Location $p
 Run-Wg tools/worldgen/roads/build_world.py --region $rid --check-route
 Run-Wg tools/worldgen/roads/build_world.py --region $rid --context --refresh-restrictions
 Run-Wg scripts/export-route.py --region $rid
} finally {
 Pop-Location
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
