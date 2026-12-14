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
 Invoke-Generator terrain2 @('-c',"import sys; sys.path.insert(0,'tools/worldgen'); from bialystok_seams import *; rid='$r'; m=json.loads((REGIONS_DIR/rid/'terrain.json').read_bytes()); bbox=regions.get(rid).bbox; z=terrain.mosaic_nodes([REPO_ROOT/f['local_path'] for f in load_manifest(m['source_manifest'])['files']],bbox); east_seam(z,bbox,m['seam_override']); q,enc=terrain.encode_u16(z); data=q.tobytes(); print(sha_bytes(data)); assert sha_bytes(data)==m['sha256_r16']; path=REPO_ROOT/m['encoding']['file']; path.write_bytes(data); Image.fromarray(q).save(path.with_suffix('.png'))")
 Invoke-Generator route2 @('tools/worldgen/roads/build_world.py','--region',$r,'--check-route')
 Invoke-Generator world2 @('tools/worldgen/roads/build_world.py','--region',$r)
 Invoke-Generator export2 @('scripts/export-route.py','--region',$r)
} finally {
 Pop-Location
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $n
}
