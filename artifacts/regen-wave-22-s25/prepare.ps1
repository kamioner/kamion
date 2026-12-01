[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '), 'Sprawdź wejścia offline i kotwice, wykonaj bazowy import i High clear/overcast')) { return }
Invoke-RegionalPrepare
