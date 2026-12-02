[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
$selected = $tiles
$expand = $false
Write-Host "Grafy i wysokości: $($selected -join ', ')"
Write-Host "Po sprawdzeniu wszystkich wejść: siatki nowych kafli i sąsiadów, KRTG/KNAV, import Low+High i High clear/overcast."
if (!$PSCmdlet.ShouldProcess(($selected -join ', '), 'Wykonaj bieżącą fazę kolejki')) { return }
Invoke-RegionalChain $selected $expand -CheckAnchorTerrain
