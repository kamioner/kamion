[CmdletBinding(SupportsShouldProcess)]
param([switch]$Wave22Accepted)
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '),'Po odbiorze fali 22 i danych GUGiK zaimportuj kafel 01 i zapisz High clear/overcast przed pracami')) { return }
if (!$Wave22Accepted) { throw 'Potwierdź odbiór fali 22 przełącznikiem -Wave22Accepted.' }
Initialize-WaveRuntime
Initialize-RegionalInputs
Assert-Inputs
if (Test-Path "$stateDir/prepare.done") { return }
foreach ($id in $anchors) { Import-Tile $id; Render-Tile $id before }
Set-Content "$stateDir/prepare.done" (Get-Date -Format o)
