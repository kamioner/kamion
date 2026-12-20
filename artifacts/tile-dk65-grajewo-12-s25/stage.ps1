$ErrorActionPreference = 'Stop'
# Staging prywatny dla tile-dk65-grajewo-12-s25: cache F:\kamion-archiwum\cache-prep\dk65-grajewo-12 -> prywatne Data\raw worktree.
# Wzorzec: artifacts/tile-dk65-grajewo-05-s25/stage.ps1 (gałąź tile-dk65-grajewo-05-s25). Bez zapisu do wspolczonych junctionow (main na C:).

$wt = (Get-Location).Path
$cache = 'F:\kamion-archiwum\cache-prep\dk65-grajewo-12'
$mainRoot = 'C:\Users\matma\Documents\Claude\kamion'
$mainDerived = "$mainRoot\Data\raw\derived"
$rid = 'dk65-grajewo-12'
$manifests = @(
    "Data\SourceManifests\wave-offline-nmt-$rid.json",
    "Data\SourceManifests\wave-offline-orto-$rid.json",
    'Data\SourceManifests\gugik-bdot10k-2004.json',
    'Data\SourceManifests\gugik-bdot10k-2008.json',
    'Data\SourceManifests\gugik-lod1-2024-2004.json',
    'Data\SourceManifests\gugik-lod1-2024-2008.json',
    'Data\SourceManifests\gugik-lod2-2017-2004.json',
    'Data\SourceManifests\gugik-lod2-2017-2008.json',
    'Data\SourceManifests\osm-geofabrik-podlaskie.json'
)

Write-Host '=== 0. Cross-check availability index vs wave manifests ==='
$avail = Get-Content -Raw -Encoding UTF8 "Data\SourceManifests\$rid.gugik-availability.json" | ConvertFrom-Json
foreach ($prod in @('NMT', 'ORTO')) {
    $id = "wave-offline-$($prod.ToLower())-$rid"
    if ($avail.datasets.$prod -cne $id) { throw "availability.datasets.$prod = $($avail.datasets.$prod) != $id" }
    $m = Get-Content -Raw -Encoding UTF8 "Data\SourceManifests\$id.json" | ConvertFrom-Json
    $aSha = ($avail.products.$prod.sha256 | ForEach-Object { $_.ToLowerInvariant() }) -join ','
    $mSha = ($m.files.sha256 | ForEach-Object { $_.ToLowerInvariant() }) -join ','
    if ($aSha -cne $mSha) { throw "SHA set mismatch for $id" }
    Write-Host "OK $prod -> $id ($($m.files.Count) files, SHA set match)"
}

Write-Host '=== 1. Collect manifest entries ==='
$entries = @()
foreach ($mPath in $manifests) {
    $m = Get-Content -Raw -Encoding UTF8 $mPath | ConvertFrom-Json
    if ($m.PSObject.Properties.Name -contains 'files') {
        foreach ($f in $m.files) {
            $entries += [pscustomobject]@{
                Manifest   = $mPath
                LocalPath  = $f.local_path -replace '/', '\'
                SizeBytes  = [int64]$f.size_bytes
                Sha256     = $f.sha256.ToLowerInvariant()
            }
        }
    } else {
        $entries += [pscustomobject]@{
            Manifest   = $mPath
            LocalPath  = $m.local_path -replace '/', '\'
            SizeBytes  = [int64]$m.size_bytes
            Sha256     = $m.sha256.ToLowerInvariant()
        }
    }
}
Write-Host "Total manifest entries: $($entries.Count)"

function Get-Sha256Hex([string]$Path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $fs = [System.IO.File]::OpenRead($Path)
        try {
            $bytes = $sha.ComputeHash($fs)
            return ([System.BitConverter]::ToString($bytes) -replace '-', '').ToLowerInvariant()
        } finally {
            $fs.Dispose()
        }
    } finally {
        $sha.Dispose()
    }
}

Write-Host '=== 2. Verify cache files (SHA256 + size) ==='
$okCount = 0
foreach ($e in $entries) {
    $src = Join-Path $cache $e.LocalPath
    if (-not (Test-Path -LiteralPath $src)) {
        throw "MISSING in cache: $src"
    }
    $len = (Get-Item -LiteralPath $src).Length
    if ($len -ne $e.SizeBytes) {
        throw "SIZE mismatch in cache: $src ($len != $($e.SizeBytes))"
    }
    $hash = Get-Sha256Hex $src
    if ($hash -ne $e.Sha256) {
        throw "SHA256 mismatch in cache: $src ($hash != $($e.Sha256))"
    }
    $okCount++
    Write-Host "OK cache [$okCount/$($entries.Count)]: $($e.LocalPath) ($len B)"
}

Write-Host '=== 3. Detach shared junctions (gugik, osm, derived) ==='
foreach ($name in @('gugik', 'osm', 'derived')) {
    $p = Join-Path $wt "Data\raw\$name"
    if (Test-Path -LiteralPath $p) {
        $item = Get-Item -LiteralPath $p -Force
        if ($item.LinkType -eq 'Junction') {
            Write-Host "Detaching junction: $p -> $($item.Target)"
            cmd /c rmdir "$p"
            if ($LASTEXITCODE -ne 0) {
                throw "Failed to detach junction $p (exit $LASTEXITCODE)"
            }
        } else {
            Write-Host "Already private directory: $p"
        }
    }
    New-Item -ItemType Directory -Force -Path $p | Out-Null
    $check = Get-Item -LiteralPath $p -Force
    if ($check.LinkType) {
        throw "ERROR: $p still has LinkType=$($check.LinkType)"
    }
}

Write-Host '=== 4. Copy from cache to private Data\raw and verify SHA256 ==='
$copied = 0
foreach ($e in $entries) {
    $src = Join-Path $cache $e.LocalPath
    $dst = Join-Path $wt $e.LocalPath
    $dstDir = Split-Path -Parent $dst
    New-Item -ItemType Directory -Force -Path $dstDir | Out-Null
    Copy-Item -LiteralPath $src -Destination $dst -Force
    $len = (Get-Item -LiteralPath $dst).Length
    if ($len -ne $e.SizeBytes) {
        throw "SIZE mismatch after copy: $dst ($len != $($e.SizeBytes))"
    }
    $hash = Get-Sha256Hex $dst
    if ($hash -ne $e.Sha256) {
        throw "SHA256 mismatch after copy: $dst ($hash != $($e.Sha256))"
    }
    $copied++
    Write-Host "COPIED [$copied/$($entries.Count)]: $($e.LocalPath)"
}

Write-Host '=== 5. Verify OSM cache pickle and copy read-only if matching ==='
$pklName = & cmd /c "$mainRoot\scripts\cli-jobs\wgpy.cmd" -c "import sys, hashlib; sys.path.insert(0, 'tools/worldgen'); import osm_extract; sha=osm_extract.load_manifest()['sha256']; tk=hashlib.sha1(repr((osm_extract.ROAD_TAGS, osm_extract.BUILDING_TAGS) if osm_extract.BUILDING_TAGS else osm_extract.ROAD_TAGS).encode()).hexdigest()[:8]; bk=hashlib.sha1(repr(tuple(osm_extract.BBOX_WGS84)).encode()).hexdigest()[:8]; print(f'bialystok_layers_{sha[:16]}_{tk}_{bk}_v{osm_extract.PARSE_VERSION}.pkl')"
$pklName = $pklName.Trim()
Write-Host "Expected OSM pickle: $pklName"
$srcPkl = Join-Path $mainDerived $pklName
$dstPkl = Join-Path $wt "Data\raw\derived\$pklName"
if (Test-Path -LiteralPath $srcPkl) {
    Copy-Item -LiteralPath $srcPkl -Destination $dstPkl -Force
    Write-Host "Copied read-only OSM pickle: $pklName ($((Get-Item -LiteralPath $dstPkl).Length) B)"
} else {
    Write-Host "OSM pickle not found in main ($srcPkl); will parse from PBF."
}

Write-Host '=== 6. Confirm isolation ==='
Get-ChildItem -LiteralPath (Join-Path $wt 'Data\raw') -Force | ForEach-Object {
    $lt = if ($_.LinkType) { $_.LinkType } else { 'PRIVATE' }
    Write-Host "  $($_.Name) : $lt"
}
Write-Host '=== STAGE DONE ==='
