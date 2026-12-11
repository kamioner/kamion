#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$id = 'bialystok-bacieczki-polnoc'
$ev = (Resolve-Path "artifacts/$id").Path
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUNBUFFERED = '1'
Push-Location "$ev/offline"
try {
    & $wg -B tools/worldgen/wave_inputs.py "$ev/wejscia" --tiles $id --write *>&1 |
        Tee-Object "$ev/wave-inputs.log" | Out-Host
    if ($LASTEXITCODE) { throw "wave_inputs: $LASTEXITCODE" }
    $timer = [Diagnostics.Stopwatch]::StartNew()
    try {
        & $wg -B tools/worldgen/build_region.py --region $id --offline-index *>&1 |
            Tee-Object "$ev/build-region.log" | Out-Host
        if ($LASTEXITCODE) { throw "build_region: $LASTEXITCODE" }
    } finally {
        $timer.Stop()
        $timer.Elapsed.TotalSeconds | Set-Content "$ev/build-region-seconds.txt"
    }
} finally {
    Pop-Location
}
