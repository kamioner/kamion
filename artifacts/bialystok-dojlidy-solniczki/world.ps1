param([switch]$QA)
$rid='bialystok-dojlidy-solniczki';$ev="artifacts/$rid";$b="Data/Regions/$rid";$main='C:/Users/matma/Documents/Claude/kamion';$wg="$main/scripts/cli-jobs/wgpy.cmd";$prep='artifacts/codex-bialystok-prep-s25';$plan="$main/$prep/wejscia";$owner="tile-$rid-s25";$env:KAMION_OFFLINE='1'; $lab="$ev/lab";$env:PYTHONUTF8='1'; $d="$lab/$b";$raw="$lab/Data/raw/derived/$rid"; 
function Invoke-TileStep($name) {
    $t=Get-Date
    & $wg -B "$ev/offline.py" @args *> "$ev/$name.log"
    $rc=$LASTEXITCODE
    "$name $rc $( ((Get-Date)-$t).TotalSeconds ) s $args" >> "$ev/times.txt"
    Get-Content "$ev/$name.log" -Tail 4
    if($rc -and !$QA){throw $name}
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'heavy'}
try {
    if(!$QA){
        Invoke-TileStep check-route tools/worldgen/roads/build_world.py --region $rid --check-route
        Invoke-TileStep world tools/worldgen/roads/build_world.py --region $rid --context --refresh-restrictions
    }
    Invoke-TileStep export scripts/export-route.py --region $rid
    Invoke-TileStep report tools/worldgen/qa_report.py --region $rid
    Invoke-TileStep top tools/worldgen/qa/junction_topview.py --region $rid --out "$PWD/$ev/junctions"
    Invoke-TileStep edge tools/worldgen/qa/edge_closures_check.py $rid
    Invoke-TileStep obstacles tools/worldgen/qa/route_obstacles.py --tiles $rid --out "$PWD/$ev/route_obstacles.json"
    & "./$ev/compare.ps1"
} finally {pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner}

