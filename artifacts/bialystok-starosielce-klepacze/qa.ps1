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
}
$q="$run/tools/worldgen"
Invoke-TileStep report "$q/qa_report.py" --region $rid
Invoke-TileStep junction "$q/qa/junction_topview.py" --region $rid --out "$PSScriptRoot/junctions"
Invoke-TileStep edges "$q/qa/edge_closures_check.py" $rid
Invoke-TileStep obstacles "$q/qa/route_obstacles.py" --tiles $rid --out "$PSScriptRoot/route_obstacles.json"
Invoke-TileStep seams "$q/qa/seams.py" --tiles "$rid,dw669-paderewskiego" --json "$PSScriptRoot/seam.json" --md "$PSScriptRoot/seam.md"
