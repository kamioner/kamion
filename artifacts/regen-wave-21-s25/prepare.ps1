[CmdletBinding(SupportsShouldProcess)]
param([switch]$Wave20Accepted)
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '), 'Sprawdź wejścia offline i kotwice, wykonaj bazowy import i High clear/overcast')) { return }
if (!$Wave20Accepted) { throw 'Potwierdź integrację odebranej zależności przez -Wave20Accepted.' }
Invoke-RegionalPrepare -CheckAnchorTerrain
