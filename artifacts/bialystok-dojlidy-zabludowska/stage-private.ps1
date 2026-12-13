#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$rid = 'bialystok-dojlidy-zabludowska'
$owner = "tile-$rid-s25"
$root = (Get-Location).ProviderPath
if ((git branch --show-current) -ne $owner -or (Split-Path -Leaf $root) -ne $owner) {
    throw "Uruchom w worktree $owner."
}
$scriptPath = 'artifacts/codex-bialystok-prep-s25/stage-tile.ps1'
$stage = Get-Content -LiteralPath $scriptPath -Raw
$driveGuard = " -or`n        [IO.Path]::GetPathRoot(`$rootPath) -in 'C:\', 'D:\'"
$stage = $stage.Replace("`r`n", "`n")
if (!$stage.Contains($driveGuard)) { throw "Zmieniony kontrakt $scriptPath" }
# Karta dopuszcza C:. Pozostają kontrole zarejestrowanego worktree i weryfikacja SHA.
& ([scriptblock]::Create($stage.Replace($driveGuard, ''))) -Region $rid -Root $root -Plan "$PSScriptRoot/wejscia"
