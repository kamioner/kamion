$ErrorActionPreference='Stop'
$ev=$PSScriptRoot
$reg='bialystok-krywlany-olmonty'
$root='C:\Users\matma\Documents\Claude\kamion'
$wg="$root/scripts/cli-jobs/wgpy.cmd"
function Assert-Ready {
 while(Test-Path "$root/artifacts/locks/PHONE_RUN"){Start-Sleep -Seconds 60}
 if(!(Test-Path "$root/artifacts/locks/heavy-slots/$(Split-Path $ev -Leaf).slot")){throw 'Brak slotu heavy'}
}
Assert-Ready
Push-Location "$ev/scratch"
try {
 foreach($pair in @("Data/raw/derived/$reg|mesh","Data/Regions/$reg|tiles/$reg")){
  $p,$target=$pair.Split('|')
  if(!(Test-Path $p)){
    New-Item -Type Directory -Force (Split-Path $p)|Out-Null
    New-Item -Type Junction -Path $p -Target (Resolve-Path $target).Path|Out-Null
  }
 }
 if(!(Test-Path "mesh/world/chunk_0_0.glb")){throw 'brak GLB'}
 & $wg -B art-source/world/materials/_src/build_all.py --check --tier High *> "$ev/pbr.log"
 if($LASTEXITCODE -eq 3){
  & $wg -B art-source/world/materials/_src/build_all.py --tier High *>> "$ev/pbr.log"
 }
 if($LASTEXITCODE){throw 'PBR'}
 # Local copy of the preflight uses the required Python launcher.
 $script=Get-Content scripts/import-region.ps1 -Raw
 $script=$script.Replace('uv run --project (Join-Path $RepoRoot ''tools/worldgen'') python','"$env:OLM_WG" -B')
 $env:OLM_WG=$wg
 $script|Set-Content scripts/olm-import.ps1
 Assert-Ready
 pwsh scripts/olm-import.ps1 -Region $reg -BuildTarget Win64 -MaterialTier High -ControlCameras "tiles/$reg/generated/control_cameras.json" *> "$ev/import.log"
 if($LASTEXITCODE){throw 'Import'}
 foreach($sky in 'clear','overcast'){
  Assert-Ready
  pwsh scripts/visual-qa.ps1 -Scene "World_$($reg)_High" -BuildTarget Win64 -Tier High -Pc -Lighting ($sky.Split('-')[0]) -Cameras 'olmonty_n,olmonty_e' -OutputDir "$ev/$sky" *> "$ev/$sky.log"
  if($LASTEXITCODE){Write-Warning $sky}
 }
} finally {Pop-Location}

