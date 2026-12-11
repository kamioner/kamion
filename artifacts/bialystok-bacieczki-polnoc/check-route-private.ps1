#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$id = 'bialystok-bacieczki-polnoc'
$owner = "tile-$id-s25"
$ev = (Resolve-Path "artifacts/$id").Path
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUNBUFFERED = '1'
$env:PYTHONUTF8 = '1'
foreach ($name in 'route_endpoints.json','overrides.yaml','junction_checks.authored.json','control_cameras_place.authored.json','world_edge.authored.json') {
    $file = "Data/Regions/$id/$name"
    if (Test-Path -LiteralPath $file) { Copy-Item -LiteralPath $file -Destination "$ev/offline/$file" }
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
Push-Location "$ev/offline"
try {
    & $wg -B tools/worldgen/roads/build_world.py --region $id --check-route *>&1 |
        Tee-Object "$ev/check-route.log" | Out-Host
    if ($LASTEXITCODE) { throw "check-route: $LASTEXITCODE" }
    & $wg -B tools/worldgen/qa/edge_closures_check.py $id *>&1 |
        Tee-Object "$ev/edge-closures-preflight.log" | Out-Host
    if ($LASTEXITCODE) { throw "edge_closures_check: $LASTEXITCODE" }
} finally {
    Pop-Location
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
