#requires -Version 7.0
$rid = 'dw676-suprasl-01'
$owner = 'tile-dw676-suprasl-01-s25'
$ev = "artifacts/$rid"
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONIOENCODING = 'utf-8'
$summary = "$ev/qa-komendy.txt"
'QA offline, uruchomione z katalogu worktree' | Set-Content $summary

function Invoke-Check([string]$Label, [string[]]$Arguments) {
    "wgpy.cmd -u -B $($Arguments -join ' ')" | Add-Content $summary
    $elapsed = [Diagnostics.Stopwatch]::StartNew()
    & $wg -u -B @Arguments 2>&1 | Tee-Object "$ev/$Label.log" | Out-Host
    $code = $LASTEXITCODE
    "exit=$code seconds=$($elapsed.Elapsed.TotalSeconds) log=$Label.log" | Add-Content $summary
    return $code
}

pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner | Tee-Object "$ev/slot-qa-acquire.log"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
try {
    $null = Invoke-Check 'check-route' @('tools/worldgen/roads/build_world.py', '--region', $rid, '--check-route')
    $exportCode = Invoke-Check 'export-route' @('scripts/export-route.py', '--region', $rid)
    $null = Invoke-Check 'qa-report' @("$ev/qa-report.py", '--region', $rid)
    $null = Invoke-Check 'junction-topview' @('tools/worldgen/qa/junction_topview.py', '--region', $rid, '--out', "$ev/junctions", '--px', '480')
    $null = Invoke-Check 'edge-closures' @('tools/worldgen/qa/edge_closures_check.py', $rid)
    if (!$exportCode) {
        $null = Invoke-Check 'route-obstacles' @('tools/worldgen/qa/route_obstacles.py', '--tiles', $rid, '--out', "$ev/route_obstacles.json")
        $null = Invoke-Check 'pomiar-eksportu' @("$ev/pomiar-eksportu.py")
    }
    foreach ($neighbour in 'bialystok-wygoda', 'dk8-wasilkow-01') {
        $null = Invoke-Check "seam-$neighbour" @('tools/worldgen/qa/seams.py', '--tiles', "$rid,$neighbour", '--json', "$ev/seam-$neighbour.json", '--md', "$ev/seam-$neighbour.md", '--all-rows')
    }
    $cache = 'Data/raw/derived'
    $null = Invoke-Check 'seam-z-wygoda' @('tools/worldgen/qa/seam_z.py', "${rid}:bialystok-wygoda", '--ways', '672184936,634965587,264218019,1174569458,249686131,1225165147,319619514', '--world', "bialystok-wygoda=$cache/bialystok-wygoda/world", '--json', "$ev/seam-z-wygoda.json")
    $null = Invoke-Check 'seam-z-wasilkow' @('tools/worldgen/qa/seam_z.py', "${rid}:dk8-wasilkow-01", '--ways', '207984398', '--world', "dk8-wasilkow-01=$cache/dk8-wasilkow-01/world", '--json', "$ev/seam-z-wasilkow.json")
    $null = Invoke-Check 'tile-graph-preview' @('tools/worldgen/streaming/tile_graph.py', '--out', "$ev/tile-graph-preview.json")
    $null = Invoke-Check 'pytest-budzety' @('-m', 'pytest', '-q', '-rs', '-p', 'no:cacheprovider', 'tests/gis/test_budget_0221.py', 'tests/gis/test_typology_0238.py', 'tests/gis/test_world_v31.py', 'tests/gis/test_hero_bridge.py')
    if ((Test-Path Data/raw/derived/bialystok-industrial-c/world) -and (Select-String -Quiet -Path "$ev/pytest-budzety.log" -Pattern 'world instances not built')) {
        $null = Invoke-Check 'pytest-bazowy-las' @("$ev/pytest-bazowy-las.py")
    }
    $null = Invoke-Check 'pytest-gis' @('-m', 'pytest', '-q', '-rs', '-p', 'no:cacheprovider', 'tests/gis/test_d67_etap4.py', 'tests/gis/test_crs.py', 'tests/gis/test_stage_turn_restrictions.py', 'tests/gis/test_region_catalog_0267.py', 'tests/gis/test_tile_graph_0235.py')
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner | Tee-Object "$ev/slot-qa-release.log"
}

