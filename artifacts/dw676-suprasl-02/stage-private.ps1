#requires -Version 7.0
param([switch]$Resume)
$ErrorActionPreference = 'Stop'
$tile = 'dw676-suprasl-02'
$worktree = (Resolve-Path "$PSScriptRoot/../..").Path
$stage = Join-Path $PSScriptRoot 'staging'
$archive = Join-Path $PSScriptRoot 'baseline.tar'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'

Set-Location -LiteralPath $worktree
if ((git branch --show-current) -ne "tile-$tile-s25") {
    throw 'Wymagany worktree tego kafla.'
}
if ((Get-Item -LiteralPath $PSScriptRoot).Attributes -band [IO.FileAttributes]::ReparsePoint) {
    throw 'Katalog artefaktów musi być prywatny.'
}
if (!$Resume -and (Test-Path -LiteralPath $stage) -and (Get-ChildItem -LiteralPath $stage -Force | Select-Object -First 1)) {
    throw "Istniejący staging: $stage. Wznów z jego katalogu."
}
if (!$Resume) {
    New-Item -ItemType Directory -Path $stage -Force | Out-Null
    $paths = @('tools/worldgen', 'scripts', 'Data/Admin', 'Data/Plans', 'Data/SourceManifests', 'Data/Regions',
        'Data/Streaming', 'art-source/world', 'tests/gis')
    git archive --format=tar --output=$archive HEAD @paths
    if ($LASTEXITCODE) { throw 'git archive zakończone błędem' }
    try {
        & "$env:SystemRoot/System32/tar.exe" -xf $archive -C $stage
        if ($LASTEXITCODE) { throw 'tar zakończone błędem' }
    } finally {
        Remove-Item -LiteralPath $archive
    }
}
foreach ($directory in 'Data/Overrides', 'docs/reports/map') {
    $destination = Join-Path $stage $directory
    [IO.Directory]::CreateDirectory((Split-Path -Parent $destination)) | Out-Null
    if (!(Test-Path -LiteralPath $destination)) {
        Copy-Item -LiteralPath $directory -Destination $destination -Recurse
    }
}

# Oficjalna kontrola oblicza mapę zweryfikowanych źródeł. Kopia trafia do stagingu
# pod artefaktami, ponieważ w tym worktree ścieżki Data/raw są współdzielone.
. ./artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region $tile -Root $worktree -CheckOnly |
    Format-List | Out-Host
$inputHashes = foreach ($rel in ($copies.Keys | Sort-Object)) {
    $entry = $copies[$rel]
    $destination = Join-Path $stage $rel
    [IO.Directory]::CreateDirectory((Split-Path -Parent $destination)) | Out-Null
    if (![IO.File]::Exists($destination)) { [IO.File]::Copy($entry.Source, $destination) }
    if (!(Test-Record $entry.Record $destination)) {
        throw "Kopia wejścia ma niezgodny SHA lub rozmiar: $rel"
    }
    [pscustomobject]@{ path = $rel; bytes = $entry.Record.size_bytes; sha256 = $entry.Record.sha256 }
}
$inputHashes | Export-Csv -Path "$PSScriptRoot/input-sha256.csv"

$registryPath = Join-Path $stage 'tools/worldgen/regions.py'
$registry = [IO.File]::ReadAllText($registryPath)
$tileDefinition = '(?s)("dw676-suprasl-02": Region\(.*?)(?=    "dw676-suprasl-03")'
$block = [regex]::Match($registry, $tileDefinition)
if (!$block.Success) { throw 'Brak oczekiwanej definicji kafla' }
$oldCounties = 'teryt_powiat="2002", teryt_powiat_extra=(''2061'',)'
$newCounties = 'teryt_powiat="2061", teryt_powiat_extra=(''2002'',)'
$changed = $block.Value.Replace($oldCounties, $newCounties)
if (!$changed.Contains($newCounties)) { throw 'Brak oczekiwanej definicji powiatów kafla' }
$adjusted = $registry.Replace($block.Value, $changed)
[IO.File]::WriteAllText($registryPath, $adjusted)
Copy-Item -LiteralPath "Data/Regions/$tile/sources.authored.json" -Destination "$stage/Data/Regions/$tile/"

Set-Location -LiteralPath $stage
$env:KAMION_OFFLINE = '1'
$env:PYTHONUNBUFFERED = '1'
& $wg -B tools/worldgen/wave_inputs.py Data/Plans/d67-etap4 --tiles $tile --write
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$timer = [Diagnostics.Stopwatch]::StartNew()
& $wg -B tools/worldgen/build_region.py --region $tile --offline-index
$result = $LASTEXITCODE
"build_region seconds=$($timer.Elapsed.TotalSeconds); exit=$result"
exit $result
