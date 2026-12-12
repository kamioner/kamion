$ErrorActionPreference='Stop'
$id='bialystok-bacieczki-dobrzyniewo'
$box="$PSScriptRoot/run"
function Copy-InputTree($dir) {
    robocopy $dir "$box/$dir" /E /XJ /R:1 /W:1 /XD .venv __pycache__ Library Temp Logs /NFL /NDL /NJH /NJS /NP
    if($LASTEXITCODE -ge 8){throw $dir}
}
foreach($dir in @('Data/SourceManifests','tools/worldgen','scripts','art-source','game/Assets','game/Packages','game/ProjectSettings',"Data/Regions/$id")){Copy-InputTree $dir}
New-Item "$box/Data/raw/derived/$id" -ItemType Directory -Force | Out-Null
if((Get-FileHash "$PSScriptRoot/heightmap_2049.r16").Hash -ne (Get-Content "Data/Regions/$id/terrain.json" -Raw | ConvertFrom-Json).sha256_r16){throw 'NMT'}
Copy-Item "$PSScriptRoot/heightmap_2049.r16" "$box/Data/raw/derived/$id/"
foreach($dir in @('Data/Admin','Data/Overrides','Data/Streaming','Data/Plans','Data/raw/cc0','Data/raw/osm','Data/raw/gugik','docs')){
 if(!(Test-Path "$box/$dir")){New-Item "$box/$dir" -ItemType Junction -Target (Resolve-Path $dir).Path | Out-Null}
}
foreach($other in @('bialystok-knyszynska','bialystok-bacieczki-polnoc','dk65-02')){Copy-InputTree "Data/Regions/$other"}
Copy-Item Data/build_regions*.json "$box/Data/"
Copy-Item .gitignore $box
exit 0


