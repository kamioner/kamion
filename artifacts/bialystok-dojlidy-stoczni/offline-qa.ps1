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

$ev = ".."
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
