$ErrorActionPreference='Stop'
$r='bialystok-bacieczki-lence'
$a="artifacts/odbior-$r-s25"
$b="$a/lab"
$w='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
$env:PYTHONUTF8='1'
function Invoke-LencePython($name) {
 & $w -B @args *> "$a/$name.txt"
 $code=$LASTEXITCODE
 Get-Content "$a/$name.txt" -Tail 4
 if($code){throw "$name $code"}
}
foreach($line in Get-Content artifacts/$r/private.log){
 if($line -match '^([A-F0-9]{64}) (Data/raw/(gugik|osm)/.+)$'){
  $f=$Matches[2]
  New-Item -Force -ItemType Directory (Split-Path "$b/$f") | Out-Null
  Copy-Item $f "$b/$f"
  if((Get-FileHash "$b/$f").Hash -ne $Matches[1]){throw $f}
 }
}
foreach($d in 'tools/worldgen','Data/SourceManifests',"Data/Regions/$r",'Data/Regions/bialystok-bacieczki-polnoc','Data/Plans','Data/Admin','Data/Overrides','Data/Streaming','art-source/world','game/Assets','game/Packages','game/ProjectSettings','scripts'){
 robocopy $d "$b/$d" /E /XJ /XD .venv __pycache__ /NFL /NDL /NJH /NJS | Out-Null
 if($LASTEXITCODE -ge 8){throw $d}
}
Copy-Item Data/*.json "$b/Data/"
New-Item -Force -ItemType Directory "$b/docs/reports/map" | Out-Null
Invoke-LencePython pins "$b/tools/worldgen/wave_inputs.py" artifacts/codex-bialystok-prep-s25/wejscia --tiles $r --write
Invoke-LencePython region "$b/tools/worldgen/build_region.py" --region $r --offline-index
Invoke-LencePython check "$b/tools/worldgen/roads/build_world.py" --region $r --check-route
Invoke-LencePython world "$b/tools/worldgen/roads/build_world.py" --region $r --context --refresh-restrictions
Invoke-LencePython export "$b/scripts/export-route.py" --region $r
