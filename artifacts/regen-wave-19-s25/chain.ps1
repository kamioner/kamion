[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
foreach ($id in $tiles) {
    $first = $id -in $newTiles -or $id -eq 'bialystok-porosly'
    Write-Host "$id build_region=$first -> build_world --context -> far_field -> export-route -> KNAV -> fidelity -> import Low+High"
}
if (!$PSCmdlet.ShouldProcess(($tiles -join ', '),'Wykonaj kolejkę szeregowo')) { return }
Initialize-WaveRuntime
if (!(Test-Path "$stateDir/prepare.done")) { throw 'Uruchom prepare.ps1.' }
$lock = Enter-WaveLock 'chain'
try {
    Initialize-RegionalInputs
    Assert-Inputs
    foreach ($id in $tiles) {
        if (Test-Path "$stateDir/tiles/$id.done") { continue }
        $log = "$evidenceDir/logs/build-$id.log"
        Invoke-WithHeavySlot $waveName $log {
            if ($id -in $newTiles -or $id -eq 'bialystok-porosly') {
                $buildArgs = @('tools/worldgen/build_region.py', '--region', $id)
                if ($id -in $newTiles) { $buildArgs += '--offline-index' }
                Invoke-WaveStep 'build_region' $python $buildArgs $log
            }
            $terrain = Get-Content "$waveRoot/Data/Regions/$id/terrain.json" -Raw | ConvertFrom-Json
            if ($terrain.missing_samples -ne 0) { throw "Braki wysokości: $id" }
            Invoke-WaveStep 'check-route' $python @('tools/worldgen/roads/build_world.py','--region',$id,'--check-route') $log
            Assert-TurnRestrictions $id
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
