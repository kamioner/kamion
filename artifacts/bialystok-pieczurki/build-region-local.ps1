$ErrorActionPreference = 'Stop'
$rid = 'bialystok-pieczurki'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$ev = $PSScriptRoot
$mirror = Join-Path $ev 'local'
$env:KAMION_OFFLINE = '1'
function Run-Wg {
    & $wg -B @args
    if ($LASTEXITCODE) { throw "wgpy exit $($LASTEXITCODE): $args" }
}
$timer = [Diagnostics.Stopwatch]::StartNew()
Run-Wg "$mirror/tools/worldgen/wave_inputs.py" "$ev/plan" --tiles $rid --write *>&1 | Tee-Object "$ev/wave-inputs.log"
Run-Wg -u "$mirror/tools/worldgen/build_region.py" --region $rid --offline-index *>&1 | Tee-Object "$ev/build_region.log"
$timer.Stop()
$timer.Elapsed.TotalSeconds | Set-Content "$ev/build_region-seconds.txt"
