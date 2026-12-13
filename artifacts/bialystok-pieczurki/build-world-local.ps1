param([switch]$RouteOnly)
$ErrorActionPreference = 'Stop'
$rid = 'bialystok-pieczurki'
$owner = "tile-$rid-s25"
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$ev = $PSScriptRoot
$mirror = Join-Path $ev 'local'
$env:KAMION_OFFLINE = '1'
function Run-Wg {
    & $wg -B @args
    if ($LASTEXITCODE) { throw "wgpy exit $($LASTEXITCODE): $args" }
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'Brak slotu heavy'}
try {
    Run-Wg "$mirror/tools/worldgen/roads/build_world.py" --region $rid --check-route *>&1 | Tee-Object "$ev/check-route.log"
    if($RouteOnly) {
        Run-Wg "$mirror/tools/worldgen/navgraph/build_route_graph.py" --region $rid --refresh-restrictions --restrictions-only *>&1 | Tee-Object "$ev/restrictions.log"
        return
    }
    $timer = [Diagnostics.Stopwatch]::StartNew()
    try {
        Run-Wg -u "$mirror/tools/worldgen/roads/build_world.py" --region $rid --context --refresh-restrictions *>&1 | Tee-Object "$ev/build_world.log"
    } finally {
        $timer.Stop()
        $timer.Elapsed.TotalSeconds | Set-Content "$ev/build_world-seconds.txt"
    }
    Run-Wg "$mirror/scripts/export-route.py" --region $rid *>&1 | Tee-Object "$ev/export-route.log"
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
