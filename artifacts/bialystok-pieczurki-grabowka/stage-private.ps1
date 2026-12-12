#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$rid = 'bialystok-pieczurki-grabowka'
$root = (Get-Location).Path
$ev = "artifacts/$rid"
$main = 'C:/Users/matma/Documents/Claude/kamion'
. ./scripts/worktree-paths.ps1
if ($root -ne [IO.Path]::GetFullPath("$main/.claude/worktrees/tile-$rid-s25") -or
    $root -notin @(Get-RegisteredWorktreePaths $root) -or
    (git branch --show-current) -ne "tile-$rid-s25") { throw 'Nieprawidłowy worktree' }
for ($dir = [IO.DirectoryInfo]::new("$root/Data/raw"); $dir; $dir = $dir.Parent) {
    $null = Get-PlainWorktreeDirectory $dir.FullName
}
$records = @(
    foreach ($product in 'nmt','orto') {
        (Get-Content "Data/SourceManifests/wave-offline-$product-$rid.json" -Raw | ConvertFrom-Json).files
    }
    foreach ($county in '2002','2061') {
        foreach ($product in 'bdot10k','lod1-2024','lod2-2017') {
            (Get-Content "Data/SourceManifests/gugik-$product-$county.json" -Raw | ConvertFrom-Json).files
        }
    }
    Get-Content Data/SourceManifests/osm-geofabrik-podlaskie.json -Raw | ConvertFrom-Json
)
function Test-Record($record, [string]$path) {
    (Test-Path -LiteralPath $path -PathType Leaf) -and
    (Get-Item -LiteralPath $path).Length -eq [long]$record.size_bytes -and
    (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -eq $record.sha256
}
foreach ($record in $records) {
    $rel = $record.local_path
    if ($rel -cnotmatch '^Data/raw/(gugik|osm)/(?:[A-Za-z0-9_-][A-Za-z0-9_.-]*/)*[A-Za-z0-9_-][A-Za-z0-9_.-]*$' -or
        $rel -match '(?:^|/)(?:CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(?:[./]|$)|\.(?:/|$)' -or
        !(Test-Record $record "$main/$rel")) { throw "Brak zweryfikowanego wejścia $rel" }
}
foreach ($name in 'derived','gugik','osm') {
    $dir = Join-Path $root "Data/raw/$name"
    $existing = Get-Item -LiteralPath $dir -Force -ErrorAction SilentlyContinue
    if ($existing -and $existing.LinkType -eq 'Junction') {
        if ([IO.Path]::GetFullPath($existing.Target) -ne [IO.Path]::GetFullPath("$main/Data/raw/$name")) {
            throw "Nieoczekiwany cel junction $dir"
        }
        [IO.Directory]::Delete($dir)
    } else { $null = Get-PlainWorktreeDirectory $dir }
    $null = [IO.Directory]::CreateDirectory($dir)
}
foreach ($record in $records) {
    $rel = $record.local_path
    $dest = Join-Path $root $rel
    $parts = $rel.Split('/')
    $parent = Join-Path $root 'Data/raw'
    foreach ($part in $parts[2..($parts.Length - 2)]) {
        $parent = Join-Path $parent $part
        $null = Get-PlainWorktreeDirectory $parent
        $null = [IO.Directory]::CreateDirectory($parent)
    }
    $existing = Get-Item -LiteralPath $dest -Force -ErrorAction SilentlyContinue
    if ($existing) {
        if (!($existing.Attributes -band [IO.FileAttributes]::ReparsePoint) -and (Test-Record $record $dest)) { continue }
        throw "Konflikt z istniejącym plikiem $dest"
    }
    $temp = Join-Path $parent ('.stage-' + [guid]::NewGuid().ToString('N'))
    try {
        [IO.File]::Copy("$main/$rel", $temp)
        if (!(Test-Record $record $temp)) { throw "Rozbieżność kopii $dest" }
        [IO.File]::Move($temp, $dest)
    } finally { [IO.File]::Delete($temp) }
}
$records | Select-Object local_path, size_bytes, sha256 | Export-Csv "$ev/stage-sha256.csv"
"Zweryfikowano $($records.Count) plików; $([long](($records | Measure-Object size_bytes -Sum).Sum)) B"
