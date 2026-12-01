[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
$selected = $tiles + $updatedAnchors
if (!$PSCmdlet.ShouldProcess(($selected -join ', '), 'Odtwórz grafy i teren, zbuduj i zaimportuj sceny')) { return }
Invoke-RegionalChain $selected $false -CheckAnchorTerrain
