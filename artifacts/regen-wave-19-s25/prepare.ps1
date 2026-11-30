[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
try { Assert-Inputs } catch { if (!$WhatIfPreference) { throw }; Write-Warning $_ }
if (!$PSCmdlet.ShouldProcess(($rebuild -join ', '),'Sprawdź dane, zaimportuj dotychczasowe sceny i zapisz High clear/overcast przed przebudową')) { return }
Initialize-WaveRuntime
if (Test-Path "$stateDir/prepare.done") { return }
foreach ($id in $rebuild) { Import-Tile $id; Render-Tile $id before }
Set-Content "$stateDir/prepare.done" (Get-Date -Format o)
