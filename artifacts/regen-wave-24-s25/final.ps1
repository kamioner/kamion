[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($route -join ', '),'Odśwież katalog, linki i graf, sprawdź szwy i budżety, renderuj High clear/overcast')) { return }
Assert-Prepared
Initialize-WaveRuntime
foreach ($id in $tiles) {
    if (!(Test-Path "$stateDir/tiles/$id.done")) { throw "Brak ukończonego kafla: $id" }
    Assert-TileScenes $id "$waveRoot/game/Assets/_Generated/World/$id"
}
$log = "$evidenceDir/logs/final.log"
# Kafle oznaczone .done mogły dostać aktualne relacje po zakończeniu chain.
foreach ($id in $tiles) {
    Assert-TurnRestrictions $id
    Invoke-WaveStep 'KRTG z zakazami OSM' $python @('tools/worldgen/navgraph/build_route_graph.py','--region',$id) $log
}
Invoke-WaveStep 'wpisy katalogu' $python @("$package/catalog.py") $log
foreach ($script in 'scripts/export-region-catalog.py','tools/worldgen/streaming/route_links.py','tools/worldgen/streaming/tile_graph.py') {
    Invoke-WaveStep $script $python @($script) $log
}
Invoke-WaveStep 'kontrola katalogu' $python @('scripts/export-region-catalog.py','--check') $log
$seams = @(Import-Csv "$planDir/szwy.csv")
$auditTiles = @(($tiles + $seams.z + $seams.do) | Sort-Object -Unique)
Invoke-WaveStep 'szwy' $python @('-m','tools.worldgen.qa.seams','--tiles',($auditTiles -join ','),'--json',"$evidenceDir/seams.json",'--md',"$evidenceDir/seams.md") $log
$report = Get-Content "$evidenceDir/seams.json" -Raw | ConvertFrom-Json
if ($report.main.summary.fail_rows -ne 0) { throw "Niezaliczone szwy. Sprawdź $evidenceDir/seams.md." }
Invoke-WaveStep 'budżety' $python @('-m','pytest','-q','tests/gis/test_budget_0221.py','tests/gis/test_typology_0238.py','tests/gis/test_world_v31.py','tests/gis/test_hero_bridge.py') $log
foreach ($id in ($anchors + $tiles)) { Render-Tile $id after }
$waves = @(19,20,21,22)
if (Test-Path "$package/../regen-wave-23-s25/check-corridors.py") { $waves += 23 }
foreach ($wave in ($waves + 24)) {
    Invoke-WaveStep "ciągłość korytarzy fali $wave" $python @("$package/../regen-wave-$wave-s25/check-corridors.py") $log
}
