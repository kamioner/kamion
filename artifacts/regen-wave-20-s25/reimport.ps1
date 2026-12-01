[CmdletBinding(SupportsShouldProcess)]
param([string]$Tile)
. "$PSScriptRoot/common.ps1"
if ($Tile -and $Tile -cnotin $tiles) { throw "Kafel poza falą: $Tile" }
$selected = if ($Tile) { $Tile } else { $tiles }
if (!$PSCmdlet.ShouldProcess(($selected -join ', '),'Ponów import Low+High po pomiarze miejsca na dysku')) { return }
Assert-Prepared
Initialize-WaveRuntime
foreach ($id in $selected) {
    if (!(Test-Path "$stateDir/tiles/$id.done")) { throw "Najpierw chain: $id" }
    Import-Tile $id
}

