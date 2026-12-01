[CmdletBinding(SupportsShouldProcess)]
param([switch]$Wave23Accepted)
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '),'Po odbiorze fali 23 i danych GUGiK zaimportuj dojazd DK65 i zapisz High clear/overcast przed pracami')) { return }
if (!$Wave23Accepted) { throw 'Potwierdź odbiór fali 23 przełącznikiem -Wave23Accepted.' }
Initialize-WaveRuntime
Assert-CacheInventory
Initialize-RegionalInputs
Assert-Inputs
if (Test-Path "$stateDir/prepare.done") { return }
foreach ($id in $anchors) { Import-Tile $id; Render-Tile $id before }
Set-Content "$stateDir/prepare.done" (Get-Date -Format o)
