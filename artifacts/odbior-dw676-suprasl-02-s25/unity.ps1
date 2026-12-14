param([switch]$RenderOnly)
$ErrorActionPreference='Stop'
$n='odbior-dw676-suprasl-02-s25'
$r='dw676-suprasl-02'
$base='C:/Users/matma/Documents/Claude/kamion'
$s="$PSScriptRoot/staging"
$script="$s/scripts/import-region.ps1"
$raw=Get-Content "$PSScriptRoot/../../scripts/import-region.ps1" -Raw
$raw.Replace("& uv run --project (Join-Path `$RepoRoot 'tools/worldgen') python", "& '$base/scripts/cli-jobs/wgpy.cmd'").Replace("& uv run --project (Join-Path `$RepoRoot 'tools/worldgen')", "& '$base/scripts/cli-jobs/wgpy.cmd'") | Set-Content $script
if(!(Test-Path "$s/Data/raw/derived/$r/world/chunk_0_0.glb")){throw 'GLB'}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $n
if($LASTEXITCODE){throw 'slot'}
try {
 Push-Location $s
 if(!$RenderOnly){
  while(Test-Path "$base/artifacts/locks/PHONE_RUN"){Start-Sleep 60}
  pwsh scripts/import-region.ps1 -Region $r -BuildTarget Win64 -MaterialTier High
  if($LASTEXITCODE){throw 'import'}
 }
 foreach($light in 'clear','overcast'){
  while(Test-Path "$base/artifacts/locks/PHONE_RUN"){Start-Sleep 60}
  pwsh scripts/visual-qa.ps1 -Scene World_dw676-suprasl-02_High -Tier High -Pc -BuildTarget Win64 -Lighting $light -OutputDir "$PSScriptRoot/$light" -Cameras 'dw676_w_rondo_kochana,dw676_e_wylot,route_s0517,route_s2238,edge-west,edge-east,edge-south'
  if($LASTEXITCODE){throw $light}
 }
}finally{Pop-Location; pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $n}

