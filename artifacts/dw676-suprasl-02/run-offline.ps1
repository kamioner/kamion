#requires -Version 7.0
param([Parameter(Mandatory)][ValidateSet('route', 'world', 'qa', 'budgets', 'gis', 'review')][string]$Step)

$ErrorActionPreference = 'Stop'
$tile = 'dw676-suprasl-02'
$owner = "tile-$tile-s25"
$worktree = (Resolve-Path "$PSScriptRoot/../..").Path
$stage = Join-Path $PSScriptRoot 'staging'
$repoPath = (Get-Item -LiteralPath $stage).FullName
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$slot = Join-Path $worktree 'scripts/unity-slot.ps1'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUNBUFFERED = '1'
$env:PYTHONIOENCODING = 'utf-8'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new()
if ((Get-Item -LiteralPath $stage).Attributes -band [IO.FileAttributes]::ReparsePoint) {
    throw 'Katalog generacji musi być prywatny.'
}

function Measure-Wg([string]$Name, [string[]]$Arguments) {
    $log = Join-Path $PSScriptRoot "$Name.log"
    "wgpy.cmd -B $Arguments" | Set-Content -LiteralPath $log
    $timer = [Diagnostics.Stopwatch]::StartNew()
    & $wg -B @Arguments 2>&1 | Tee-Object -FilePath $log -Append | Out-Host
    $stepExit = $LASTEXITCODE
    "seconds=$($timer.Elapsed.TotalSeconds); exit=$stepExit" | Tee-Object -FilePath $log -Append | Out-Host
    $stepExit
}

function Invoke-RegionQa {
    Measure-Wg 'qa_report' @('tools/worldgen/qa_report.py', '--region', $tile)
    Measure-Wg 'junction_topview' @('tools/worldgen/qa/junction_topview.py', '--region', $tile, '--out', "$PSScriptRoot/junctions")
    Measure-Wg 'edge_closures' @('tools/worldgen/qa/edge_closures_check.py', $tile)
    Measure-Wg 'route_obstacles' @('tools/worldgen/qa/route_obstacles.py', '--tiles', $tile, '--out', "$PSScriptRoot/route_obstacles.json")
    Measure-Wg 'audit-built' @("$PSScriptRoot/audit-built.py", "$PSScriptRoot/audit-built.json")
}

function Invoke-BudgetTests {
    Measure-Wg 'pytest-budzety' @('-m', 'pytest', '-q', 'tests/gis/test_budget_0221.py', 'tests/gis/test_typology_0238.py',
        'tests/gis/test_world_v31.py', 'tests/gis/test_hero_bridge.py')
}

if ($Step -in 'route', 'world') {
    $dir = "Data/Regions/$tile"
    Get-ChildItem -LiteralPath "$worktree/$dir" -File |
        Where-Object { $_.Name -like '*.authored.json' -or $_.Name -in 'route_endpoints.json', 'overrides.yaml' } |
        Copy-Item -Destination "$stage/$dir"
}
if ($Step -in 'qa', 'review') {
    $streaming = 'game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming'
    [IO.Directory]::CreateDirectory("$stage/$streaming") | Out-Null
    Copy-Item -LiteralPath "$worktree/$streaming/route_links.json" -Destination "$stage/$streaming"
    Copy-Item -LiteralPath "$worktree/Data/Regions/$tile/junction_checks.authored.json" -Destination "$stage/Data/Regions/$tile"
}
if ($Step -in 'budgets', 'review') {
    $instances = 'Data/raw/derived/bialystok-industrial-c/world'
    [IO.Directory]::CreateDirectory("$stage/$instances") | Out-Null
    Get-ChildItem -LiteralPath "$worktree/$instances" -File -Filter 'instances_*.json' |
        Copy-Item -Destination "$stage/$instances"
}

Set-Location -LiteralPath $repoPath
pwsh -NoProfile -File $slot -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    $result = switch ($Step) {
        'route' { Measure-Wg 'check-route' @('tools/worldgen/roads/build_world.py', '--region', $tile, '--check-route') }
        'world' {
            $route = Measure-Wg 'check-route' @('tools/worldgen/roads/build_world.py', '--region', $tile, '--check-route')
            if ($route) {
                $route
            } else {
                $world = Measure-Wg 'build_world' @('tools/worldgen/roads/build_world.py', '--region', $tile, '--context', '--refresh-restrictions')
                if ($world) { $world } else { Measure-Wg 'export-route' @('scripts/export-route.py', '--region', $tile) }
            }
        }
        'qa' { Invoke-RegionQa }
        'budgets' { Invoke-BudgetTests }
        'review' {
            Invoke-RegionQa
            Invoke-BudgetTests
            Measure-Wg 'pytest-etap4' @('-m', 'pytest', '-q', 'tests/gis/test_d67_etap4.py', 'tests/gis/test_crs.py')
            Measure-Wg 'pytest-gis' @('-m', 'pytest', '-q', 'tests/gis', '--tb=line')
        }
        'gis' { Measure-Wg 'pytest-gis' @('-m', 'pytest', '-q', 'tests/gis') }
    }
    $failed = @($result | Where-Object { $_ -ne 0 })
} finally {
    pwsh -NoProfile -File $slot -Release -Pool heavy -Owner $owner
}
if ($failed.Count) { exit 1 }

