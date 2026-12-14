$ErrorActionPreference='Stop'
$src=Get-Content -Raw -Encoding utf8 artifacts/codex-bialystok-prep-s25/stage-tile.ps1
$start=$src.IndexOf("function Test-RawPath")
. ([scriptblock]::Create($src.Substring($start,$src.IndexOf('# Frozen',$start)-$start)))
foreach ($suffix in '',"+","`n") {
    $path="Data/raw/gugik/test.zip$suffix"
    "B-1026 suffix=$([int]$suffix[0]) accepted=$(Test-RawPath $path)"
}
