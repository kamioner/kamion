[CmdletBinding(SupportsShouldProcess)]
param([switch]$Wave19Accepted)
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '), 'Sprawdź wejścia offline i kotwice, wykonaj bazowy import i High clear/overcast')) { return }
if (!$Wave19Accepted) { throw 'Potwierdź integrację odebranej zależności przez -Wave19Accepted.' }
Invoke-RegionalPrepare
