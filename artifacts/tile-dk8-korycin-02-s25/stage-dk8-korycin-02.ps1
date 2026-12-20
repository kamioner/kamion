#requires -Version 7.0
# tile-dk8-korycin-02-s25: staging danych z cache F: do PRYWATNEGO Data/raw worktree.
# Cache jest tylko do odczytu; junctiony Data/raw/gugik i Data/raw/osm odpinamy (unlink, nigdy rekursywnie),
# potem kopiujemy pliki z cache i weryfikujemy SHA256 wg Data/SourceManifests. derived zostaje wspolnym junctionem.
[CmdletBinding()]
param(
    [string]$Region = 'dk8-korycin-02',
    [string]$CacheRoot = 'F:\kamion-archiwum\cache-prep\dk8-korycin-02',
    [switch]$CheckOnly
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Resolve-Path "$PSScriptRoot\..\..").ProviderPath   # worktree
$manifestDir = Join-Path $root 'Data\SourceManifests'
$outCsv = Join-Path $PSScriptRoot 'hashes.csv'

function Read-Manifest([string]$Id) {
    Get-Content -LiteralPath (Join-Path $manifestDir "$Id.json") -Raw | ConvertFrom-Json
}
function Assert-File($File, $Path) {
    $item = Get-Item -LiteralPath $Path -Force
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint -or $item.PSIsContainer -or
        $item.Length -ne $File.size_bytes -or (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $File.sha256) {
        throw "Niezgodny plik: $Path"
    }
}

# 1. Spójność indeksu offline (jak stage-podlasie.ps1 CheckOnly)
$index = Read-Manifest "$Region.gugik-availability"
$manifestIds = @{
    NMT  = $index.datasets.NMT
    ORTO = $index.datasets.ORTO
}
foreach ($p in 'NMT','ORTO') {
    $m = Read-Manifest $manifestIds[$p]
    if ($m.region -cne $Region) { throw "Zly region w manifeście $($manifestIds[$p])" }
    if (($m.files.sha256 -join ',') -cne ($index.products.$p.sha256 -join ',')) { throw "Niespojne SHA między availability a $($manifestIds[$p])" }
}
$files = @()
foreach ($p in 'NMT','ORTO') { $files += (Read-Manifest $manifestIds[$p]).files }
foreach ($county in '2002') {
    foreach ($type in 'bdot10k','lod1-2024','lod2-2017') { $files += (Read-Manifest "gugik-$type-$county").files }
}
$osm = Read-Manifest 'osm-geofabrik-podlaskie'
$files += @([pscustomobject]@{ local_path = $osm.local_path; size_bytes = $osm.size_bytes; sha256 = $osm.sha256; godlo = $null })
foreach ($file in $files) {
    if ($file.local_path -cnotmatch '^Data/raw/(gugik/[a-z0-9-]+|osm)/[A-Za-z0-9_-][A-Za-z0-9_.-]*[A-Za-z0-9]\z') {
        throw "Nieprawidlowa sciezka raw: $($file.local_path)"
    }
    Assert-File $file (Join-Path $CacheRoot $file.local_path)
}

# 2. Styk rocznikow NMT z sasiadem dk8-korycin-01 (wspolne godla na szwie x=776971 musza byc tymi samymi plikami)
$seam = Read-Manifest 'gugik-nmt-2025-dk8-korycin-01'
$nmt02 = Read-Manifest $manifestIds.NMT
$shared = @('N-34-107-A-d-1-1','N-34-107-A-d-1-3')
foreach ($godlo in $shared) {
    $a = $nmt02.files | Where-Object godlo -eq $godlo
    $b = $seam.files | Where-Object godlo -eq $godlo
    if (-not $a -or -not $b -or $a.local_path -cne $b.local_path -or $a.sha256 -cne $b.sha256 -or $a.akt_rok -cne '2025' -or $b.akt_rok -cne '2025') {
        throw "Szew NMT z dk8-korycin-01 niezgodny dla godla $godlo"
    }
}
$years = @($nmt02.files | ForEach-Object akt_rok | Sort-Object -Unique)
if ($years -join ',' -ne '2025') { throw "NMT kafla nie jest w jednym roczniku: $($years -join ',')" }
$ortoYears = @((Read-Manifest $manifestIds.ORTO).files | ForEach-Object akt_rok | Sort-Object -Unique)

if (-not $CheckOnly) {
    # 3. Odpięcie junctionow (tylko unlink, nigdy nie kasujemy zawartosci wspolnego katalogu)
    $raw = Join-Path $root 'Data\raw'
    foreach ($name in 'gugik','osm') {
        $path = Join-Path $raw $name
        $old = Get-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        if ($old -and $old.LinkType -eq 'Junction') { [IO.Directory]::Delete($path) }
        elseif ($old -and $old.LinkType) { throw "$path jest linkiem typu $($old.LinkType) - nie odpinam" }
        if (Test-Path -LiteralPath $path) { throw "$path istnieje jako zwykly katalog - nie nadpisuje" }
        $null = New-Item -ItemType Directory -Force -Path $path
    }
    # 4. Kopiowanie z weryfikacja SHA miejsca docelowego
    foreach ($file in $files) {
        $dest = Join-Path $root $file.local_path
        $parent = Split-Path $dest
        $null = New-Item -ItemType Directory -Force -Path $parent
        if (Get-Item -LiteralPath $dest -Force -ErrorAction SilentlyContinue) { Assert-File $file $dest; continue }
        $tmp = Join-Path $parent ([guid]::NewGuid().ToString('N'))
        try {
            [IO.File]::Copy((Join-Path $CacheRoot $file.local_path), $tmp)
            Assert-File $file $tmp
            [IO.File]::Move($tmp, $dest)
        } finally { if ([IO.File]::Exists($tmp)) { [IO.File]::Delete($tmp) } }
    }
}

function Get-Prop($Obj, [string]$Name) {
    $p = $Obj.PSObject.Properties[$Name]
    if ($p) { $p.Value } else { $null }
}
$rows = foreach ($file in $files) {
    $src = Join-Path $CacheRoot $file.local_path
    $dst = Join-Path $root $file.local_path
    $destOk = if (-not $CheckOnly) { try { Assert-File $file $dst; 'OK' } catch { "BRAK" } } else { 'cache-only' }
    $godlo = Get-Prop $file 'godlo'
    [pscustomobject]@{
        godlo = $godlo; local_path = $file.local_path
        size_bytes = $file.size_bytes; sha256 = $file.sha256
        cache_sha_ok = 'OK'; dest = $destOk
    }
}
$rows | Export-Csv -LiteralPath $outCsv -NoTypeInformation -Encoding utf8
Write-Output ("staged {0} files; NMT years={1}; ORTO years={2}; CheckOnly={3}" -f $files.Count, ($years -join ','), ($ortoYears -join ','), $CheckOnly)
