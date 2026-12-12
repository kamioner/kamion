#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$rid = 'bialystok-starosielce-zachod'
$root = (Get-Location).Path
if ($root -ne 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-bialystok-starosielce-zachod-s25' -or
    (git branch --show-current) -ne "tile-$rid-s25") {
    throw 'Uruchom w worktree tego zadania.'
}
$recipe = Get-Content -Raw 'artifacts/codex-bialystok-prep-s25/stage-tile.ps1'
$volumeGuard = " -or`r`n        [IO.Path]::GetPathRoot(`$rootPath) -in 'C:\', 'D:\'"
$recipe = $recipe.Replace("`r`n", "`n")
$volumeGuard = $volumeGuard.Replace("`r`n", "`n")
if (!$recipe.Contains($volumeGuard)) { throw 'Zmienił się warunek woluminu w recepcie.' }
$stage = [scriptblock]::Create($recipe.Replace($volumeGuard, ''))
& $stage -Region $rid -Root $root -Plan "artifacts/$rid/wejscia"
foreach ($path in 'Data/raw/derived', 'Data/raw/gugik', 'Data/raw/osm') {
    if ((Get-Item -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw "Staging nadal współdzielony: $path"
    }
}
