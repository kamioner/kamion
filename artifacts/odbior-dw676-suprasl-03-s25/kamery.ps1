$ErrorActionPreference='Stop'
$scene='World_dw676-suprasl-03_High'
$cams='dw676-zachod,dw676-rondo,dw676-polnoc,karakule-polnoc,karakule-poludnie,route-s0129,route-s0386,route-s0644,edge-west,edge-north,edge-south,edge-east,ortho-tile'
Push-Location "$PSScriptRoot/tmp"
try {
  foreach($light in 'clear','overcast'){
    pwsh scripts/visual-qa.ps1 -Scene $scene -BuildTarget Win64 -Tier High -Pc -Lighting $light -Cameras $cams -OutputDir "$PSScriptRoot/$light" *> "$PSScriptRoot/$light.log"
    Get-Content "$PSScriptRoot/$light.log" -Tail 6
    if($LASTEXITCODE){throw "VQA $light exit $LASTEXITCODE"}
  }
} finally {Pop-Location}
