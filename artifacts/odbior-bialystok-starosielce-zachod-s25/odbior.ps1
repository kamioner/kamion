$ErrorActionPreference='Stop'
$r='bialystok-starosielce-zachod'
$n="odbior-$r-s25"
$py='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:PYTHONUTF8=1
$env:KAMION_OFFLINE=1
$s="$PSScriptRoot/run"
function Copy-Inputs($dir){
 robocopy $dir "$s/$dir" /E /XJ /R:1 /W:1 /XD .venv __pycache__ /NFL /NDL /NJH /NJS | Out-Null
 if($LASTEXITCODE -ge 8){throw $dir}
}
foreach($d in 'art-source','docs/reports/map','game','Data/raw/cc0','scripts','tools/worldgen','Data/SourceManifests','Data/Streaming','Data/Overrides','Data/Admin',"Data/Regions/$r",'Data/Regions/dw669-starosielce','Data/Regions/bialystok-porosly'){Copy-Inputs $d}
New-Item -Force -ItemType Directory "$s/scripts","$s/Data/raw" | Out-Null
Copy-Item scripts/export-route.py "$s/scripts"
foreach($d in 'osm','gugik'){
 if(!(Test-Path "$s/Data/raw/$d")){New-Item -ItemType Junction -Path "$s/Data/raw/$d" -Target (Resolve-Path "Data/raw/$d").Path | Out-Null}
}
function Invoke-Generator($label,[string[]]$argv){
 & $py -B -u @argv *> "$PSScriptRoot/$label.log"
 Get-Content "$PSScriptRoot/$label.log" -Tail 8
 if($LASTEXITCODE){throw $label}
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $n
if($LASTEXITCODE){throw 'heavy'}
try {
 Push-Location $s
 Invoke-Generator terrain @('-c',"import sys; sys.path.insert(0,'tools/worldgen'); import build_region as b; i='$r'; reg=b.regions.get(i); d=b.DERIVED/i; print(d); print(b.build_terrain(reg,b.REGIONS_DIR/i,d,'wave-offline-nmt-'+i,margin=32)[0]); print(b.build_ortho(reg,d,'wave-offline-orto-'+i,True))")
 foreach($file in 'heightmap_2049.r16','ortho_0p25m.tif'){
 $hash=(Get-FileHash "Data/raw/derived/$r/$file").Hash
 if(!(Select-String -Quiet -Path "../../$r/sha256.txt" -Pattern "$hash .*?/$file")){throw $file}
 }
 Invoke-Generator route @('tools/worldgen/roads/build_world.py','--region',$r,'--check-route')
 Invoke-Generator world @('tools/worldgen/roads/build_world.py','--region',$r)
 Invoke-Generator export @('scripts/export-route.py','--region',$r)
} finally {
 Pop-Location
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $n
}


