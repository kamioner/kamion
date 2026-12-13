$ErrorActionPreference='Stop'
$Plan='artifacts/codex-bialystok-prep-s25/wejscia'
$Region='bialystok-bagnowka'
$catalog='Data/SourceManifests'
$src=Get-Content -Raw -Encoding utf8 artifacts/codex-bialystok-prep-s25/stage-tile.ps1
$start=$src.IndexOf('function Read-Manifest')
. ([scriptblock]::Create($src.Substring($start,$src.IndexOf('function Test-Record')-$start)))
$start=$src.IndexOf("foreach (`$product in")
$check=[scriptblock]::Create($src.Substring($start,$src.IndexOf("foreach (`$package in",$start)-$start))
$pins=Import-Csv "$Plan/cache.csv"
$all=@(Import-Csv "$Plan/arkusze.csv" | Where-Object region -eq $Region)
$orto=@($all | Where-Object produkt -eq ORTO)
$nmt=@($all | Where-Object produkt -eq NMT)
foreach ($n in $nmt.Count,1,0) {
    $sheets=$orto+@($nmt | Select-Object -First $n)
    try { $files=@(& $check); "B-1018 NMT $n/$($nmt.Count) ORTO $($orto.Count) files $($files.Count)" }
    catch { "B-1018 $n $_" }
}
