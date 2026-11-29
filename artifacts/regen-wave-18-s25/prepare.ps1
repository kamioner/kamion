[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
Write-Host "Plan: audyt WN dla $($fullQueue.Count) kafli -> import istniejących GLB dla $($cameraQueue.Count) kafli -> High clear i overcast (przed)."
if (-not $PSCmdlet.ShouldProcess(($cameraQueue.tile -join ', '), 'Przygotuj stan przed falą')) {
    if ($WhatIfPreference) { & "$waveDir/vqa.ps1" -Phase before -WhatIf }
    return
}
Initialize-WaveRuntime
$lock = Enter-WaveLock 'prepare'
try {
    if (Test-Path -LiteralPath "$stateDir/prepare.done") {
        Write-Host 'Przygotowanie już zakończone.'
        return
    }
    if (Get-ChildItem -LiteralPath "$stateDir/tiles" -Filter '*.world') {
        throw 'Regeneracja już się zaczęła. Zachowaj istniejącą bazę visual-QA.'
    }
    $log = "$evidenceDir/logs/prepare.log"
    Invoke-WaveStep 'audyt WN przed' $python (@('tools/worldgen/qa/hv_wires_audit.py',
        '--json', "$evidenceDir/hv_wires_before.json", '--regions') + $fullQueue.tile) $log
    & "$waveDir/vqa.ps1" -Phase before
    Set-Content -LiteralPath "$stateDir/prepare.done" -Value (Get-Date -Format o)
}
finally { $lock.Dispose() }
