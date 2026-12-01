[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '), 'SprawdĹş wejĹ›cia offline i kotwice, wykonaj bazowy import i High clear/overcast')) { return }
Invoke-RegionalPrepare
