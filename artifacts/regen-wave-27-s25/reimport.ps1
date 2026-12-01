[CmdletBinding(SupportsShouldProcess)]
param([string]$Tile)
. "$PSScriptRoot/common.ps1"
$rebuilt = if (Test-Path "$stateDir/rebuilt.txt") { @(Get-Content "$stateDir/rebuilt.txt") } else { @() }
$known = @(($tiles + $anchors + $rebuilt) | Sort-Object -Unique)
if ($Tile -and $Tile -cnotin $known) { throw "Kafel poza falą: $Tile" }
$selected = if ($Tile) { @($Tile) } else { $rebuilt }
if (!$selected.Count) { throw 'Najpierw ukończ chain.' }
if (!$PSCmdlet.ShouldProcess(($selected -join ', '), 'Sprawdź odciski i ponów import Low+High')) { return }
Invoke-RegionalReimport $selected
