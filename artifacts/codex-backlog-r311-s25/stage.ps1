$ErrorActionPreference = 'Stop'
$src = Get-Content -Raw artifacts/codex-bialystok-prep-s25/stage-tile.ps1
# Only validation and counting, no staging or access to the actual cache.
$code = $src.Substring($src.IndexOf('function Test-Record'), $src.IndexOf('$pins =') - $src.IndexOf('function Test-Record')) +
    $src.Substring($src.IndexOf('$copies = @{}'), $src.IndexOf('if (!$CheckOnly) {', $src.IndexOf('$copies = @{}')) - $src.IndexOf('$copies = @{}'))
$cachePath = Join-Path $PSScriptRoot ([guid]::NewGuid())
$rel = 'Data/raw/osm/sample.bin'
$file = Join-Path $cachePath $rel
New-Item -ItemType File -Force -Path $file | Out-Null
try {
    New-Item -ItemType Directory -Path "$cachePath/Data/SourceManifests" | Out-Null
    [IO.File]::WriteAllBytes($file, [byte[]](42))
    $sha = (Get-FileHash $file).Hash
    foreach ($sizes in @(1,1.4,$true,2)) {
        $records = foreach ($n in $sizes) {
            [pscustomobject]@{local_path=$rel; size_bytes=$n; sha256=$sha}
        }
        try {
            . ([scriptblock]::Create($code))
            "B-1005 size=$sizes accepted bytes=$bytes"
        } catch { "B-1005 size=$sizes rejected $_" }
    }
} finally { Remove-Item -LiteralPath $file; [IO.Directory]::Delete((Split-Path $file)); [IO.Directory]::Delete("$cachePath/Data/raw"); [IO.Directory]::Delete("$cachePath/Data/SourceManifests"); [IO.Directory]::Delete("$cachePath/Data"); [IO.Directory]::Delete($cachePath) }


