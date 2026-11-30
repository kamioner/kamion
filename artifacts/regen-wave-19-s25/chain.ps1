[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
foreach ($id in $tiles) {
    $first = $id -in $newTiles -or $id -eq 'bialystok-porosly'
    Write-Host "$id build_region=$first -> build_world --context -> far_field -> export-route -> KNAV -> fidelity -> import Low+High"
}
if (!$PSCmdlet.ShouldProcess(($tiles -join ', '),'Wykonaj kolejkę szeregowo')) { return }
Initialize-WaveRuntime
Assert-Inputs
if (!(Test-Path "$stateDir/prepare.done")) { throw 'Uruchom prepare.ps1.' }
$lock = Enter-WaveLock 'chain'
try {
    foreach ($id in $tiles) {
        if (Test-Path "$stateDir/tiles/$id.done") { continue }
        $log = "$evidenceDir/logs/build-$id.log"
        Invoke-WithHeavySlot $waveName $log {
            if ($id -in $newTiles) {
                Invoke-WaveStep 'ingest' $python @('tools/worldgen/ingest.py','--region',$id) $log
            }
            if ($id -in $newTiles -or $id -eq 'bialystok-porosly') {
                Invoke-WaveStep 'build_region' $python @('tools/worldgen/build_region.py','--region',$id) $log
            }
            Invoke-WaveBuild $id $waveName $log
            Invoke-WaveStep 'far_field' $python @('tools/worldgen/streetscape/far_field.py','--region',$id) $log
            Invoke-WaveStep 'export-route' $python @('scripts/export-route.py','--region',$id) $log
            Invoke-WaveNavMap $id $log
            Invoke-WaveFidelity $id $log
        }
        Import-Tile $id
        if ($id -in $newTiles) { Render-Tile $id before }
        Set-Content "$stateDir/tiles/$id.done" (Get-Date -Format o)
    }
} finally { $lock.Dispose() }
