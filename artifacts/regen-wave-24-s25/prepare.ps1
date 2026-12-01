[CmdletBinding(SupportsShouldProcess)]
param([switch]$Wave21Accepted)
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '), 'Sprawdź wejścia offline i kotwice, wykonaj bazowy import i High clear/overcast')) { return }
if (!$Wave21Accepted) { throw 'Potwierdź integrację odebranej zależności przez -Wave21Accepted.' }
Invoke-RegionalPrepare
