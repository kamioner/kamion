[CmdletBinding(SupportsShouldProcess)]
param([switch]$Wave19Accepted)
. "$PSScriptRoot/common.ps1"
try { Assert-Inputs } catch { if (!$WhatIfPreference) { throw }; Write-Warning $_ }
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '),'Po odbiorze fali 19 i danych GUGiK zaimportuj oba kafle i zapisz High clear/overcast przed pracami')) { return }
if (!$Wave19Accepted) { throw 'Potwierdź odbiór fali 19 przełącznikiem -Wave19Accepted.' }
Initialize-WaveRuntime
if (Test-Path "$stateDir/prepare.done") { return }
foreach ($id in $anchors) { Import-Tile $id; Render-Tile $id before }
Set-Content "$stateDir/prepare.done" (Get-Date -Format o)
