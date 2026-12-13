$ErrorActionPreference='Stop'
$rid='bialystok-starosielce-klepacze'
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
$env:PYTHONIOENCODING='utf-8'
$run="$PSScriptRoot/scratch/run"
function Invoke-TileStep($name) {
    $start=Get-Date
    $log="$PSScriptRoot/$name.log"
    & $wg -B -u @args *> $log
    $rc=$LASTEXITCODE
    Add-Content "$PSScriptRoot/times.txt" "$start $name $rc $(((Get-Date)-$start).TotalSeconds)s $args"
    Get-Content $log -Tail 10
    if($rc){throw $name}
}
Invoke-TileStep check tools/worldgen/roads/build_world.py --region $rid --check-route
Invoke-TileStep world "$run/tools/worldgen/roads/build_world.py" --region $rid --context --refresh-restrictions
Invoke-TileStep export "$run/scripts/export-route.py" --region $rid
