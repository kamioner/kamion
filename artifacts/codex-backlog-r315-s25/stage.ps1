$ErrorActionPreference='Stop'
$src=Get-Content -Raw -Encoding utf8 artifacts/codex-bialystok-prep-s25/stage-tile.ps1
$start=$src.IndexOf("foreach ($"+"package in")
$check=[scriptblock]::Create($src.Substring($start,$src.IndexOf('$authored =',$start)-$start))
$packages=@([pscustomobject]@{paczka='bdot10k';teryt='2002'})
function Read-Manifest($Id) {
    if ($Id -ne 'gugik-bdot10k-2002') {throw $Id}
    Get-Content -Raw "Data/SourceManifests/gugik-bdot10k-$county.json" | ConvertFrom-Json
}
foreach ($county in '2002','2001') {
    $files=@(& $check)
    "B-1022 expected 2002 actual $county count $($files.Count) path $($files[0].local_path)"
}
