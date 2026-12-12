#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$rid = 'bialystok-dojlidy-zabludowska'
$owner = "tile-$rid-s25"
if ((git branch --show-current) -ne $owner) { throw "Uruchom w worktree $owner." }
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTEST_ADDOPTS = '-p no:cacheprovider'
$ev = 'artifacts/bialystok-dojlidy-zabludowska'
$failed = @{}
function Run-QA([string]$Log, [string[]]$Arguments) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    & $wg -B -u @Arguments 2>&1 | Tee-Object (Join-Path $ev "$Log.log") | Out-Host
    $code = $LASTEXITCODE
    "exit=$code seconds=$($clock.Elapsed.TotalSeconds)" | Set-Content (Join-Path $ev "$Log-time.txt")
    if ($code -ne 0) { $failed[$Log] = $code }
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    Run-QA 'pytest-budzety' @('-m', 'pytest', '-q', '-rs', '--basetemp', "$ev/pytest-budget-$([guid]::NewGuid().ToString('N'))",
        'tests/gis/test_budget_0221.py', 'tests/gis/test_typology_0238.py',
        'tests/gis/test_world_v31.py', 'tests/gis/test_hero_bridge.py')
    Run-QA 'gis-qa-report' @('-c', "import sys; from pathlib import Path; sys.path.insert(0, 'tools/worldgen'); import qa_report; qa_report.OUT = Path('$ev/gis'); qa_report.main()", '--region', $rid)
    Run-QA 'junction-topview' @('tools/worldgen/qa/junction_topview.py', '--region', $rid, '--out', "$ev/junctions", '--px', '720')
    Run-QA 'route-obstacles' @('tools/worldgen/qa/route_obstacles.py', '--tiles', $rid, '--out', "$ev/route_obstacles.json")
    Run-QA 'world-audit' @("$ev/audit-world.py")
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
if ($failed.Count) { $failed | Out-Host; exit 1 }
