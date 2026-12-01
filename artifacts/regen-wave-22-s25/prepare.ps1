[CmdletBinding(SupportsShouldProcess)]
param([switch]$Wave21Accepted)
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '),'Po odbiorze fali 21 i danych GUGiK zaimportuj oba kafle i zapisz High clear/overcast przed pracami')) { return }
if (!$Wave21Accepted) { throw 'Potwierdź odbiór fali 21 przełącznikiem -Wave21Accepted.' }
Initialize-WaveRuntime
Initialize-RegionalInputs
Assert-Inputs
if (Test-Path "$stateDir/prepare.done") { return }
foreach ($id in $anchors) { Import-Tile $id; Render-Tile $id before }
Set-Content "$stateDir/prepare.done" (Get-Date -Format o)
