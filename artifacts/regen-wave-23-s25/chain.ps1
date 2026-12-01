[CmdletBinding(SupportsShouldProcess)]
param([switch]$Pilot)
. "$PSScriptRoot/common.ps1"
$selected = if ($Pilot) { $tiles[0..1] } else { $tiles }
foreach ($id in $selected) {
    Write-Host "$id offline-index -> build_region -> NoData/IDW -> check-route -> turn_restrictions -> build_world --context -> far_field -> export-route -> KNAV -> fidelity -> import Low+High"
}
if (!$PSCmdlet.ShouldProcess(($selected -join ', '),'Wykonaj kolejkę szeregowo')) { return }
Assert-Prepared
Initialize-WaveRuntime
$lock = Enter-WaveLock 'chain'
try {
    Initialize-RegionalInputs
    Assert-Inputs
    foreach ($id in $selected) {
        if (Test-Path "$stateDir/tiles/$id.done") { continue }
        $log = "$evidenceDir/logs/build-$id.log"
        Invoke-WithHeavySlot $waveName $log {
            Invoke-WaveStep 'build_region' $python @('tools/worldgen/build_region.py','--region',$id,'--offline-index') $log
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
        Render-Tile $id before
        Set-Content "$stateDir/tiles/$id.done" (Get-Date -Format o)
    }
} finally { $lock.Dispose() }
