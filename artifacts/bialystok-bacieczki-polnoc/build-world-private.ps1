#requires -Version 7.0
param([switch]$QaOnly)
$ErrorActionPreference = 'Stop'
$id = 'bialystok-bacieczki-polnoc'
$owner = "tile-$id-s25"
$ev = (Resolve-Path "artifacts/$id").Path
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUNBUFFERED = '1'
$env:PYTHONUTF8 = '1'

function Run-Wg([string]$Log, [string[]]$Arguments) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    Write-Host "wgpy -B $($Arguments -join ' ')"
    & $wg -B @Arguments *>&1 | Tee-Object "$ev/$Log.log" | Out-Host
    $code = $LASTEXITCODE
    $timer.Stop()
    [pscustomobject]@{ etapa = $Log; exit_code = $code; seconds = $timer.Elapsed.TotalSeconds;
                      command = "wgpy -B $($Arguments -join ' ')" } |
        Export-Csv "$ev/etapy.csv" -NoTypeInformation -Append
    return $code
}

foreach ($name in 'route_endpoints.json','overrides.yaml','junction_checks.authored.json','control_cameras_place.authored.json','world_edge.authored.json') {
    $file = "Data/Regions/$id/$name"
    if (Test-Path -LiteralPath $file) { Copy-Item -LiteralPath $file -Destination "$ev/offline/$file" }
}

pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
Push-Location "$ev/offline"
try {
    if (!$QaOnly) {
        if ((Run-Wg check-route @('tools/worldgen/roads/build_world.py','--region',$id,'--check-route')) -ne 0) {
            throw 'Brak trasy kontrolnej. Sprawdź check-route.log.'
        }
        if ((Run-Wg edge-closures-preflight @('tools/worldgen/qa/edge_closures_check.py',$id)) -ne 0) {
            Write-Host 'Preflight znalazł pary potencjalnie kolidujących zapór. Szczegóły w raporcie.'
        }
        if ((Run-Wg build_world @('tools/worldgen/roads/build_world.py','--region',$id,'--context','--refresh-restrictions')) -ne 0) {
            throw 'build_world: sprawdź build_world.log'
        }
        if ((Run-Wg export-route @('scripts/export-route.py','--region',$id)) -ne 0) {
            throw 'export-route: sprawdź export-route.log'
        }
    }

    $qa = [ordered]@{
        'qa-report' = @('tools/worldgen/qa_report.py','--region',$id)
        'junction-topview' = @('tools/worldgen/qa/junction_topview.py','--region',$id,'--out',"$ev/junctions",'--px','450')
        'edge-closures' = @('tools/worldgen/qa/edge_closures_check.py',$id)
        'route-obstacles' = @('tools/worldgen/qa/route_obstacles.py','--tiles',$id,'--out',"$ev/route_obstacles.json")
        'seam-kleeberga' = @('tools/worldgen/qa/seams.py','--tiles',"$id,bialystok-kleeberga",'--json',"$ev/seam-kleeberga.json",'--md',"$ev/seam-kleeberga.md",'--all-rows')
        'pytest-budzety' = @('-m','pytest','-q','-p','no:cacheprovider','tests/gis/test_budget_0221.py','tests/gis/test_typology_0238.py','tests/gis/test_world_v31.py','tests/gis/test_hero_bridge.py')
        'pytest-gis-szwy' = @('-m','pytest','-q','-p','no:cacheprovider','tests/gis/test_kleeberga_0206.py',
            'tests/gis/test_wave_offline.py','tests/gis/test_qa_tools_0219.py','tests/gis/test_seam_taper_0275.py',
            'tests/gis/test_seams_p3_0304.py','tests/gis/test_seam_service_road_s25.py')
    }
    $qa['pytest-gis'] = @('-m','pytest','-q','-p','no:cacheprovider','tests/gis')
    foreach ($item in $qa.GetEnumerator()) { [void](Run-Wg $item.Key $item.Value) }
    Get-ChildItem 'docs/reports/map' -Filter "${id}_*" -File | Copy-Item -Destination $ev
} finally {
    Pop-Location
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
