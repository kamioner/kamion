[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '), 'Sprawdź dane i NoData kotwicy, wykonaj bazowy import i High clear/overcast')) { return }
Invoke-RegionalPrepare -CheckAnchorTerrain
