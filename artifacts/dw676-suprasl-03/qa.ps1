#requires -Version 7.0
param([switch]$TestsOnly, [switch]$All)

$rid = 'dw676-suprasl-03'
$owner = 'tile-dw676-suprasl-03-s25'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUNBUFFERED = '1'
$env:PYTEST_ADDOPTS = '-p no:cacheprovider'
$failures = [Collections.Generic.List[string]]::new()

function Run-Wg([string]$Log, [string[]]$Arguments) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    & $wg -B @Arguments 2>&1 | Tee-Object (Join-Path $PSScriptRoot "$Log.log") | Out-Host
    $code = $LASTEXITCODE
    "$Log exit=$code seconds=$($clock.Elapsed.TotalSeconds)" |
        Tee-Object (Join-Path $PSScriptRoot 'timings.txt') -Append | Out-Host
    if ($code) { $failures.Add("$Log ($code)") }
}

Push-Location -LiteralPath $repo
try {
    pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
    if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
    try {
        if ($TestsOnly -or $All) {
            Push-Location -LiteralPath (Join-Path $PSScriptRoot '.qa-repo')
            try {
                Run-Wg pytest-budzety @(
                    '-m', 'pytest', '-q', '-ra',
                    'tests/gis/test_budget_0221.py', 'tests/gis/test_typology_0238.py',
                    'tests/gis/test_world_v31.py', 'tests/gis/test_hero_bridge.py'
                )
                Run-Wg pytest-gis @('-m', 'pytest', '-q', '-ra', 'tests/gis')
            } finally { Pop-Location }
        }
        if (-not $TestsOnly) {
            $qaReport = 'import sys; from pathlib import Path; sys.path.insert(0, "tools/worldgen"); import qa_report; qa_report.OUT = Path(sys.argv.pop(1)); qa_report.main()'
            Run-Wg qa-report @('-c', $qaReport, (Join-Path $PSScriptRoot 'gis'), '--region', $rid)
            Run-Wg junction-topview @('tools/worldgen/qa/junction_topview.py', '--region', $rid, '--out', (Join-Path $PSScriptRoot 'junctions'))
            Run-Wg edge-closures @('tools/worldgen/qa/edge_closures_check.py', $rid)
            Run-Wg route-obstacles @('tools/worldgen/qa/route_obstacles.py', '--tiles', $rid, '--out', (Join-Path $PSScriptRoot 'route_obstacles.json'))
        }
    } finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner }
} finally { Pop-Location }

if ($failures.Count) { throw "Bramki z niezerowym wynikiem: $($failures -join ', ')" }
