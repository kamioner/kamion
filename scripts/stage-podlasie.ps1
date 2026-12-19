#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^podlaskie-[0-9]{3}-[0-9]{3}$')][string]$Region,
    [string]$CacheRoot,
    [switch]$CheckOnly,
    [switch]$DetachDerived
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/worktree-paths.ps1"
$root = (Resolve-Path "$PSScriptRoot/..").ProviderPath
$registered = @(Get-RegisteredWorktreePaths $root)
if (!$CheckOnly -and ($root -notin $registered -or $root -eq $registered[0])) {
    throw 'Run the script from a registered secondary worktree.'
}
$rows = @(Import-Csv "$root/Data/Plans/podlasie-s25/coverage.csv" | Where-Object id -CEQ $Region)
if ($rows.Count -ne 1 -or $rows[0].missing_nmt -ne '0' -or $rows[0].missing_orto -ne '0') {
    throw "No approved coverage for $Region"
}
$row = $rows[0]
if (!$CacheRoot) {
    $job = if ([int]$row.card -le 20) { 'codex-podlasie-prep-s25' } elseif ([int]$row.card -le 80) { 'codex-podlasie-prep2-s25' } elseif ([int]$row.card -le 160) { 'codex-podlasie-prep3-s25' } elseif ([int]$row.card -le 260) { 'codex-podlasie-prep4-s25' } else { 'codex-podlasie-prep5-s25' }
    $CacheRoot = Join-Path $root "artifacts/$job/cache"
}
function Read-PodlasieManifest([string]$Id) {
    Get-Content -LiteralPath "$root/Data/SourceManifests/$Id.json" -Raw | ConvertFrom-Json
}
function Assert-PodlasieFile($File, $Path) {
    $item = Get-Item -LiteralPath $Path -Force
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint -or $item.PSIsContainer -or
        $item.Length -ne $File.size_bytes -or (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $File.sha256) {
        throw "Invalid file: $Path"
    }
}
$policyPath = "Data/Overrides/adr0960/$Region.json"
$sourcePath = "$root/Data/Regions/$Region/sources.authored.json"
$source = if (Test-Path -LiteralPath $sourcePath) { Get-Content $sourcePath -Raw | ConvertFrom-Json }
if (($source -and $source.PSObject.Properties["adr0960"]) -or (Test-Path -LiteralPath "$root/$policyPath")) {
    function Assert-Overlay($Record, $Expected) {
        if ($Record.path -cne $Expected -or (Get-FileHash -LiteralPath "$root/$Expected").Hash -ne $Record.sha256) {
            throw "ADR 0960 SHA mismatch for $Expected"
        }
    }
    Assert-Overlay $source.adr0960 $policyPath
    $policy = Get-Content "$root/$policyPath" -Raw | ConvertFrom-Json
    if ($policy.region -cne $Region -or $policy.missing_after -ne 0) { throw "Invalid ADR 0960 overlay" }
    Assert-Overlay $policy.mask "Data/Overrides/adr0960/$Region-mask.tif"
    if ($policy.PSObject.Properties["continuation"]) {
        Assert-Overlay $policy.continuation "Data/Overrides/adr0960/$Region-border.tif"
    }
    if ($policy.counts.grid1 -gt 0) { Assert-Overlay $policy.grid1 "Data/Overrides/adr0960/$Region-grid1.tif" }
}
$index = Read-PodlasieManifest "$Region.gugik-availability"
$files = @(
    foreach ($product in 'nmt','orto') {
        $id = "wave-offline-$product-$Region"
        $manifest = Read-PodlasieManifest $id
        if ($index.datasets.$product -cne $id -or $manifest.files.Count -ne [int]$row.$product -or
            ($manifest.files.sha256 -join ',') -cne ($index.products.$product.sha256 -join ',')) {
            throw "Inconsistent offline index: $id"
        }
        $manifest.files
    }
    if ([int]$row.card -ge 261) {
        $sources = Get-Content -LiteralPath "$root/Data/Regions/$Region/sources.authored.json" -Raw | ConvertFrom-Json
        if ($sources.PSObject.Properties['nmt_fallback_manifest']) {
            $fallback = "wave-offline-nmt-fallback-$Region"
            if ($sources.nmt_fallback_manifest -cne $fallback) { throw "Invalid fallback for $Region" }
            (Read-PodlasieManifest $fallback).files
        }
    }
    foreach ($county in $row.counties.Split(' ')) {
        if ($county -notin '1410','1415','1416','1426','1429','2001','2002','2003','2004','2005','2006','2007','2008','2009','2010','2011','2012','2013','2014','2062','2063','2805','2816') { throw "Invalid county: $county" }
        foreach ($type in 'bdot10k','lod1-2024','lod2-2017') {
            (Read-PodlasieManifest "gugik-$type-$county").files
        }
    }
    Read-PodlasieManifest 'osm-geofabrik-podlaskie'
)
foreach ($file in $files) {
    if ($file.local_path -cnotmatch '^Data/raw/(gugik/[a-z0-9-]+|gugik-wave21/(?:bdot10k|lod1-2024|lod2-2017)-2805|osm)/[A-Za-z0-9_-][A-Za-z0-9_.-]*[A-Za-z0-9]\z') {
        throw "Invalid raw path: $($file.local_path)"
    }
    Assert-PodlasieFile $file (Join-Path $CacheRoot $file.local_path)
}
if (!$CheckOnly) {
    $raw = Join-Path $root 'Data/raw'
    for ($dir = [IO.DirectoryInfo]::new($raw); $dir; $dir = $dir.Parent) {
        $null = Get-PlainWorktreeDirectory $dir.FullName
    }
    $names = @('gugik','osm')
    if ($files.local_path -like 'Data/raw/gugik-wave21/*') { $names += 'gugik-wave21' }
    if ([int]$row.card -gt 80 -and ([IO.DriveInfo]::new([IO.Path]::GetPathRoot($root))).AvailableFreeSpace -lt 40GB) {
        throw 'Less than 40 GiB free before staging'
    }
    if ($DetachDerived) { $names += 'derived' }
    else { $null = Get-PlainWorktreeDirectory (Join-Path $raw 'derived') }
    foreach ($name in $names) {
        $path = Join-Path $raw $name
        $old = Get-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        if ($old -and $old.LinkType -eq 'Junction') {
            # Non-recursive unlink only. Never traverse the shared directory.
            [IO.Directory]::Delete($path)
        }
        $null = Get-PlainWorktreeDirectory $path
    }
    foreach ($file in $files) {
        $dest = Join-Path $root $file.local_path
        $parent = Split-Path $dest
        $null = Get-PlainWorktreeDirectory $parent
        $null = [IO.Directory]::CreateDirectory($parent)
        if (Get-Item -LiteralPath $dest -Force -ErrorAction SilentlyContinue) {
            Assert-PodlasieFile $file $dest
            continue
        }
        $tmp = Join-Path $parent ([guid]::NewGuid().ToString('N'))
        try {
            if ([int]$row.card -gt 80 -and ([IO.DriveInfo]::new([IO.Path]::GetPathRoot($dest))).AvailableFreeSpace -lt (40GB + $file.size_bytes)) {
                throw "Insufficient space to preserve 40 GiB for $dest"
            }
            [IO.File]::Copy((Join-Path $CacheRoot $file.local_path), $tmp)
            Assert-PodlasieFile $file $tmp
            [IO.File]::Move($tmp,$dest)
        } finally {
            if ([IO.File]::Exists($tmp)) { [IO.File]::Delete($tmp) }
        }
    }

}
[pscustomobject]@{ Region=$Region; Files=$files.Count; CheckOnly=[bool]$CheckOnly }
