#requires -Version 7.0
param([switch]$CheckOnly)
$ErrorActionPreference = 'Stop'
$rid = 'bialystok-dojlidy-stoczni'
$root = (Get-Location).Path
if ((git branch --show-current) -ne "tile-$rid-s25" -or $root -ne (git rev-parse --show-toplevel).Replace('/', '\')) {
    throw 'Uruchom w katalogu głównym worktree przydzielonego dla tego kafla.'
}
$stage = Get-Content 'artifacts/codex-bialystok-prep-s25/stage-tile.ps1' -Raw
# Zlecenie dopuszcza C:. Kontrole fizycznej ścieżki, junctionów i SHA wykonuje skrypt bazowy.
$driveGuard = ' -or\s+\[IO\.Path\]::GetPathRoot\(\$rootPath\) -in [^)]*'
$catalogRead = '    Get-Content -LiteralPath (Join-Path $catalog "$Id.json") -Raw | ConvertFrom-Json'
if ($stage -notmatch $driveGuard -or !$stage.Contains($catalogRead)) {
    throw 'Zmieniono kontrakt stage-tile.ps1. Sprawdź adapter.'
}
$stage = [regex]::Replace($stage, $driveGuard, '')
$readLocal = '    $path = Join-Path $catalog "$Id.json"
    if (!(Test-Path -LiteralPath $path)) { $path = Join-Path $Plan "catalog/$Id.json" }
    Get-Content -LiteralPath $path -Raw | ConvertFrom-Json'
$stage = $stage.Replace($catalogRead, $readLocal)
& ([scriptblock]::Create($stage)) -Region $rid -Root $root -Plan "$PSScriptRoot/wejscia" -CheckOnly:$CheckOnly
