$ErrorActionPreference = 'Stop'
$src = Get-Content -Raw artifacts/codex-bialystok-prep-s25/stage-tile.ps1
$start = $src.IndexOf('if (!$packages.Count')
$end = $src.IndexOf('$records =', $start)
$check = [scriptblock]::Create($src.Substring($start,$end-$start))
$Region = 'bialystok-bagnowka'
$all = @(Import-Csv artifacts/codex-bialystok-prep-s25/wejscia/paczki-powiatowe.csv | Where-Object region -eq $Region)
foreach ($n in $all.Count,1,0) {
    $packages = @($all | Select-Object -First $n)
    try { & $check; "B-1014 $n OK $($packages.paczka)" }
    catch { "B-1014 $n $_" }
}
