#requires -Version 7.0
param([Parameter(Mandatory)][ValidateSet('route', 'world', 'qa', 'budgets', 'gis')][string]$Step)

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

if ($Step -in 'route', 'world') {
    $dir = "Data/Regions/$tile"
    Get-ChildItem -LiteralPath "$worktree/$dir" -File |
        Where-Object { $_.Name -like '*.authored.json' -or $_.Name -in 'route_endpoints.json', 'overrides.yaml' } |
        Copy-Item -Destination "$stage/$dir"
}
if ($Step -eq 'qa') {
    $streaming = 'game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming'
    [IO.Directory]::CreateDirectory("$stage/$streaming") | Out-Null
    Copy-Item -LiteralPath "$worktree/$streaming/route_links.json" -Destination "$stage/$streaming"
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
        'qa' {
            Measure-Wg 'qa_report' @('tools/worldgen/qa_report.py', '--region', $tile)
            Measure-Wg 'junction_topview' @('tools/worldgen/qa/junction_topview.py', '--region', $tile, '--out', "$PSScriptRoot/junctions")
            Measure-Wg 'edge_closures' @('tools/worldgen/qa/edge_closures_check.py', $tile)
            Measure-Wg 'route_obstacles' @('tools/worldgen/qa/route_obstacles.py', '--tiles', $tile, '--out', "$PSScriptRoot/route_obstacles.json")
        }
        'budgets' {
            Measure-Wg 'pytest-budzety' @('-m', 'pytest', '-q', 'tests/gis/test_budget_0221.py', 'tests/gis/test_typology_0238.py',
                'tests/gis/test_world_v31.py', 'tests/gis/test_hero_bridge.py')
        }
        'gis' { Measure-Wg 'pytest-gis' @('-m', 'pytest', '-q', 'tests/gis') }
    }
    $failed = @($result | Where-Object { $_ -ne 0 })
} finally {
    pwsh -NoProfile -File $slot -Release -Pool heavy -Owner $owner
}
if ($failed.Count) { exit 1 }
