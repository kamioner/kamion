$ErrorActionPreference='Stop'
$src=Get-Content -Raw -Encoding utf8 artifacts/codex-bialystok-prep-s25/stage-tile.ps1
$start=$src.IndexOf('        if ($pin -and')
$probe=[scriptblock]::Create($src.Substring($start,$src.IndexOf('    Read-Manifest ''osm-',$start)-$start).TrimEnd().TrimEnd('}'))
$Region='bialystok-starosielce-klepacze'
$pin=(Get-Content "Data/Regions/$Region/sources.authored.json" -Raw | ConvertFrom-Json -AsHashtable).pins
function Read-Manifest($Id) {
    $data=Get-Content "Data/SourceManifests/$Id.json" -Raw | ConvertFrom-Json
    $data.region=$candidate
    $data
}
foreach ($candidate in $Region,'monki') {
    $files=@(& $probe)
    "B-1030 region=$candidate files=$($files.Count)"
}
