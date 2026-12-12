#requires -Version 7.0
param([ValidateSet('World', 'QA')][string]$Stage)

$ErrorActionPreference = 'Stop'
$rid = 'bialystok-bagnowka'
$owner = "tile-$rid-s25"
$ev = "artifacts/$rid"
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUNBUFFERED = '1'
$env:PYTHONUTF8 = '1'

if ((git branch --show-current) -ne $owner) { throw 'Uruchom w worktree Bagnówki.' }
foreach ($dir in 'derived', 'gugik', 'osm') {
    if ((Get-Item "Data/raw/$dir").Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw "Data/raw/$dir wymaga prywatnego stagingu."
    }
}

function Invoke-Wg([string]$Log, [string[]]$Arguments) {
    $file = "$ev/$Log.log"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    "wgpy.cmd -B $Arguments" | Set-Content -Encoding utf8 $file
    & $wg -B @Arguments 2>&1 | Tee-Object -Append $file | Out-Host
    $code = $LASTEXITCODE
    "exit=$code seconds=$($watch.Elapsed.TotalSeconds)" | Tee-Object -Append $file | Out-Host
    return $code
}

function Require-Success([int]$Code, [string]$Step) {
    if ($Code) { throw "$Step zakończył się kodem $Code." }
}

pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
Require-Success $LASTEXITCODE 'Slot heavy'
try {
    if ($Stage -eq 'World') {
        Require-Success (Invoke-Wg 'check-route' @('tools/worldgen/roads/build_world.py', '--region', $rid, '--check-route')) 'Kontrola trasy'
        Require-Success (Invoke-Wg 'build_world' @('tools/worldgen/roads/build_world.py', '--region', $rid, '--context', '--refresh-restrictions')) 'Budowa świata'
        Require-Success (Invoke-Wg 'export-route' @('scripts/export-route.py', '--region', $rid)) 'Eksport trasy'
    } else {
        $codes = [ordered]@{}
        $codes['qa-report'] = Invoke-Wg 'qa-report' @('-c', "import sys; from pathlib import Path; sys.path[:0] = ['tools/worldgen']; import qa_report; qa_report.OUT = Path('$ev/gis'); qa_report.main()", '--region', $rid)
        $codes['junctions'] = Invoke-Wg 'junctions' @('tools/worldgen/qa/junction_topview.py', '--region', $rid, '--out', "$ev/junctions", '--px', '476')
        $codes['edge-closures'] = Invoke-Wg 'edge-closures' @('tools/worldgen/qa/edge_closures_check.py', $rid)
        $codes['route-obstacles'] = Invoke-Wg 'route-obstacles' @('tools/worldgen/qa/route_obstacles.py', '--tiles', $rid, '--out', "$ev/route_obstacles.json")
        $codes['pytest-budzety'] = Invoke-Wg 'pytest-budzety' @('-m', 'pytest', '-q', '-ra', 'tests/gis/test_budget_0221.py', 'tests/gis/test_typology_0238.py', 'tests/gis/test_world_v31.py', 'tests/gis/test_hero_bridge.py')
        foreach ($neighbour in 'bialystok-wygoda', 'dw676-suprasl-02', 'bialystok-pieczurki', 'bialystok-bagnowka-sowlany') {
            if (!(Test-Path "Data/Regions/$neighbour/roads.graph.json")) { continue }
            $name = "seam-$neighbour"
            $codes[$name] = Invoke-Wg $name @('tools/worldgen/qa/seams.py', '--tiles', "$rid,$neighbour", '--json', "$ev/$name.json", '--md', "$ev/$name.md")
        }
        $codes | ConvertTo-Json | Set-Content -Encoding utf8 "$ev/qa-exit-codes.json"
    }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
