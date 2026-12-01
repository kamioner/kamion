[CmdletBinding(SupportsShouldProcess)]
param([switch]$Pilot, [switch]$PilotAccepted)
. "$PSScriptRoot/common.ps1"
if ($Pilot -and $PilotAccepted) { throw 'Wybierz -Pilot albo -PilotAccepted.' }
$selected = if ($PilotAccepted) { $tiles } else { $pilotTiles }
$expand = [bool]$PilotAccepted
Write-Host "Grafy i wysokoĹ›ci: $($selected -join ', ')"
Write-Host "Po sprawdzeniu wszystkich wejĹ›Ä‡: siatki nowych kafli i sÄ…siadĂłw, KRTG/KNAV, import Low+High i High clear/overcast."
if (!$PSCmdlet.ShouldProcess(($selected -join ', '), 'Wykonaj bieĹĽÄ…cÄ… fazÄ™ kolejki')) { return }
Invoke-RegionalChain $selected $expand
