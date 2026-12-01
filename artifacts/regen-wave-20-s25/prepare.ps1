[CmdletBinding(SupportsShouldProcess)]
param([switch]$Wave19Accepted)
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '), 'SprawdĹş wejĹ›cia offline i kotwice, wykonaj bazowy import i High clear/overcast')) { return }
if (!$Wave19Accepted) { throw 'PotwierdĹş integracjÄ™ odebranej zaleĹĽnoĹ›ci przez -Wave19Accepted.' }
Invoke-RegionalPrepare
