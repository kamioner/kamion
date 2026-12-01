[CmdletBinding(SupportsShouldProcess)]
param([string]$Tile)
. "$PSScriptRoot/common.ps1"
$rebuilt = if (Test-Path "$stateDir/rebuilt.txt") { @(Get-Content "$stateDir/rebuilt.txt") } else { @() }
$known = @(($tiles + $anchors + $rebuilt) | Sort-Object -Unique)
if ($Tile -and $Tile -cnotin $known) { throw "Kafel poza falÄ…: $Tile" }
$selected = if ($Tile) { @($Tile) } elseif ($rebuilt.Count) { $rebuilt } else { $known }
if (!$PSCmdlet.ShouldProcess(($selected -join ', '), 'Zweryfikuj odciski i ponĂłw import Low+High')) { return }
Invoke-RegionalReimport $selected
