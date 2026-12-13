#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$rid = 'bialystok-pieczurki-grabowka'
$owner = "tile-$rid-s25"
$ev = "artifacts/$rid"
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUNBUFFERED = '1'
$env:PYTHONIOENCODING = 'utf-8'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new()
$stageResults = [Collections.Generic.List[object]]::new()

function Invoke-Stage([string]$name, [string[]]$arguments) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    Write-Host "wgpy -B $($arguments -join ' ')"
    & $wg -B @arguments 2>&1 | Tee-Object "$ev/$name.log" | Out-Host
    $code = $LASTEXITCODE
    $stageResults.Add([pscustomobject]@{
        stage = $name
        exit = $code
        seconds = [math]::Round($timer.Elapsed.TotalSeconds, 2)
        command = "wgpy -B $($arguments -join ' ')"
    })
    $stageResults | Export-Csv "$ev/world-commands.csv"
    return $code
}

pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    $connected = Invoke-Stage 'route-check' @('tools/worldgen/roads/build_world.py', '--region', $rid, '--check-route')
    if ($connected -eq 0) {
        $world = Invoke-Stage 'build_world' @('tools/worldgen/roads/build_world.py', '--region', $rid, '--context', '--refresh-restrictions')
        if ($world -eq 0) {
            $null = Invoke-Stage 'export-route' @('scripts/export-route.py', '--region', $rid)
            $null = Invoke-Stage 'qa-report' @("$ev/qa-report-private.py", '--region', $rid)
            $null = Invoke-Stage 'junction-topview' @('tools/worldgen/qa/junction_topview.py', '--region', $rid, '--out', "$ev/junctions", '--px', '476')
            $null = Invoke-Stage 'edge-closures' @('tools/worldgen/qa/edge_closures_check.py', $rid)
            $null = Invoke-Stage 'route-obstacles' @('tools/worldgen/qa/route_obstacles.py', '--tiles', $rid, '--out', "$ev/route_obstacles.json")
        }
    }
    $null = Invoke-Stage 'pytest-budzety' @('-m', 'pytest', '-q', '-p', 'no:cacheprovider',
        'tests/gis/test_budget_0221.py', 'tests/gis/test_typology_0238.py', 'tests/gis/test_world_v31.py',
        'tests/gis/test_hero_bridge.py')
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
if (@($stageResults | Where-Object exit -ne 0).Count) { exit 1 }
