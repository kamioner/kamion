[CmdletBinding(SupportsShouldProcess)]
param([switch]$Wave20Accepted)
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '),'Po odbiorze fali 20 i danych GUGiK zaimportuj Mońki i zapisz High clear/overcast przed pracami')) { return }
if (!$Wave20Accepted) { throw 'Potwierdź odbiór fali 20 przełącznikiem -Wave20Accepted.' }
Initialize-WaveRuntime
Initialize-RegionalInputs
Assert-Inputs
if (Test-Path "$stateDir/prepare.done") { return }
foreach ($id in $anchors) { Import-Tile $id; Render-Tile $id before }
Set-Content "$stateDir/prepare.done" (Get-Date -Format o)
