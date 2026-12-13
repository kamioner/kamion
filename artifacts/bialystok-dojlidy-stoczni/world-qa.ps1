#requires -Version 7.0
param([switch]$TestsOnly)
$ErrorActionPreference = 'Stop'
$rid = 'bialystok-dojlidy-stoczni'
$owner = "tile-$rid-s25"
$ev = "artifacts/$rid"
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUNBUFFERED = '1'
$env:MPLBACKEND = 'Agg'
function Run-Wg([string]$Log, [string[]]$Arguments) {
    $file = "$ev/$Log.log"
    "wgpy.cmd -B $($Arguments -join ' ')" | Set-Content $file
    $watch = [Diagnostics.Stopwatch]::StartNew()
    & $wg -B @Arguments 2>&1 | Tee-Object -Append $file | Out-Host
    $code = $LASTEXITCODE
    "Exit $code, seconds $($watch.Elapsed.TotalSeconds)" | Tee-Object -Append $file | Out-Host
    return $code
}

pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    if (!$TestsOnly) {
        if (Run-Wg check-route @('tools/worldgen/roads/build_world.py', '--region', $rid, '--check-route')) {
            throw 'Test połączenia trasy nie przeszedł.'
        }
        if (Run-Wg build_world @('tools/worldgen/roads/build_world.py', '--region', $rid, '--context', '--refresh-restrictions')) {
            throw 'Generacja świata nie powiodła się.'
        }
        @"

- Wygenerowano GLB i zasoby świata z kontekstem oraz odświeżono restrykcje. Czasy i statystyki w $ev/build_world.log.
- Następny krok: wgpy.cmd -B scripts/export-route.py --region $rid.
"@ | Add-Content STATUS.md -Encoding utf8
        git add STATUS.md "Data/Regions/$rid"
        git add -f "$ev/check-route.log" "$ev/build_world.log"
        $nav = 'game/Assets/_Project/UI/Resources/CabDisplay/Nav'
        Get-ChildItem $nav -File -Filter "$rid*" | ForEach-Object { git add -- "$nav/$($_.Name)" }
        git commit -m 'wip(stoczni): wygeneruj świat i restrykcje'
        if ($LASTEXITCODE) { throw 'Nie zapisano WIP budowy świata.' }
        if (Run-Wg export-route @('scripts/export-route.py', '--region', $rid)) {
            throw 'Eksport trasy nie powiódł się.'
        }
        $qa = "import sys;from pathlib import Path;sys.path.insert(0,'tools/worldgen');import qa_report;q=Path('$ev/qa').resolve();qa_report.OUT=q;qa_report.main()"
        $null = Run-Wg qa_report @('-c', $qa, '--region', $rid)
        $null = Run-Wg junctions @('tools/worldgen/qa/junction_topview.py', '--region', $rid, '--out', "$ev/junctions", '--px', '480')
        $null = Run-Wg edge-closures @('tools/worldgen/qa/edge_closures_check.py', $rid)
        $null = Run-Wg route-obstacles @('tools/worldgen/qa/route_obstacles.py', '--tiles', $rid, '--out', "$ev/route_obstacles.json")
        foreach ($neighbour in 'bialystok-dojlidy-kolonia','bialystok-dojlidy-zabludowska') {
            if (Test-Path "Data/Regions/$neighbour/roads.graph.json") {
                $null = Run-Wg "seam-$neighbour" @('tools/worldgen/qa/seams.py', '--tiles', "$rid,$neighbour", '--json', "$ev/seam-$neighbour.json", '--md', "$ev/seam-$neighbour.md")
            } else {
                "UNVERIFIED — brak Data/Regions/$neighbour/roads.graph.json" | Set-Content "$ev/seam-$neighbour.log"
            }
        }
    }
    $code = Run-Wg pytest-budzety @('-m', 'pytest', '-p', 'no:cacheprovider', '-q', '-ra',
        'tests/gis/test_budget_0221.py', 'tests/gis/test_typology_0238.py', 'tests/gis/test_world_v31.py',
        'tests/gis/test_hero_bridge.py')
    if ($code) { throw "Testy budżetowe: exit $code" }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}

