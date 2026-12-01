[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($rebuild -join ', '),'Sprawdź dane, zaimportuj dotychczasowe sceny i zapisz High clear/overcast przed przebudową')) { return }
Initialize-WaveRuntime
Initialize-RegionalInputs
Assert-Inputs
if (Test-Path "$stateDir/prepare.done") { return }
foreach ($id in $rebuild) { Import-Tile $id; Render-Tile $id before }
Set-Content "$stateDir/prepare.done" (Get-Date -Format o)
