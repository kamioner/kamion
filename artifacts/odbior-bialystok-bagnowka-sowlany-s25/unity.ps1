$ErrorActionPreference='Stop'
$r='bialystok-bagnowka-sowlany'
$owner="odbior-$r-s25"
$a=$PSScriptRoot
$env:PYTHONUTF8=1
function Wait-PhoneFree {
 while(Test-Path C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN){Start-Sleep -Seconds 60}
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'slot'}
try {
 Push-Location "$a/p"
 if(!(Test-Path "game/Assets/_Project/_Generated/$r/World_${r}_High.unity") -and !$env:SOWLANY_VQA_ONLY){
 Wait-PhoneFree
 pwsh scripts/import-region.ps1 -Region $r -BuildTarget Win64 -MaterialTier High *> "$a/import.log"
 if($LASTEXITCODE){throw 'import'}
 }
 foreach($light in 'clear','overcast'){
 Wait-PhoneFree
 pwsh scripts/visual-qa.ps1 -Scene "World_${r}_High" -BuildTarget Win64 -Tier High -Lighting $light -OutputDir "$a/$light" *> "$a/$light.log"
 "$light rc=$LASTEXITCODE"
 }
} finally {
 Pop-Location
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
