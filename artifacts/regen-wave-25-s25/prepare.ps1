[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '), 'Sprawdź dane i wykonaj bazowy import oraz High clear/overcast')) { return }
Invoke-RegionalPrepare -CheckAnchorTerrain -UpdateTiles $updatedAnchors
