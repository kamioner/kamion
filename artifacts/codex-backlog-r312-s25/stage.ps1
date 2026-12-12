$ErrorActionPreference = 'Stop'
$src = Get-Content -Raw artifacts/codex-bialystok-prep-s25/stage-tile.ps1
$start = $src.IndexOf('foreach ($product in')
$end = $src.IndexOf('foreach ($package in', $start)
$select = [scriptblock]::Create($src.Substring($start,$end-$start))
$Region = 'bialystok-bagnowka'
$sheets = foreach ($p in 'NMT','ORTO') {
    [pscustomobject]@{produkt=$p; 'godło_1_5000'='A'; status='LOKALNIE'}
}
$pins = foreach ($p in 'NMT','ORTO') {
    [pscustomobject]@{manifest="gugik-$p-test"; godlo='A'; local_path="Data/raw/gugik/$p.bin"; sha256=('a'*64)}
}
function Read-Manifest($Id) {
    $file = $pins | Where-Object manifest -eq $Id
    $kind = if ($Id -like '*NMT*') { $declared } else { 'ORTO' }
    [pscustomobject]@{product=$kind;files=@($file)}
}
foreach ($declared in 'NMT','ORTO') {
    $rows = @(& $select)
    "B-1010 NMT manifest product=$declared selected=$($rows.Count) $($rows.local_path)"
}
