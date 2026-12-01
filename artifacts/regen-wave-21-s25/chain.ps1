[CmdletBinding(SupportsShouldProcess)]
param([switch]$Pilot, [switch]$PilotAccepted)
. "$PSScriptRoot/common.ps1"
if ($Pilot -and $PilotAccepted) { throw 'Wybierz -Pilot albo -PilotAccepted.' }
$selected = if ($PilotAccepted) { $tiles } else { $pilotTiles }
$expand = [bool]$PilotAccepted
Write-Host "Grafy i wysokości: $($selected -join ', ')"
Write-Host "Po sprawdzeniu wszystkich wejść: siatki nowych kafli i sąsiadów, KRTG/KNAV, import Low+High i High clear/overcast."
if (!$PSCmdlet.ShouldProcess(($selected -join ', '), 'Wykonaj bieżącą fazę kolejki')) { return }
Invoke-RegionalChain $selected $expand -CheckAnchorTerrain
