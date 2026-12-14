$ErrorActionPreference='Stop'
$r='bialystok-dojlidy-izabelin'
$n="odbior-$r-s25"
$a=$PSScriptRoot
$x="D:\$n"
$env:TEMP=$env:TMP="$x/temp"
New-Item $env:TEMP -ItemType Directory -Force | Out-Null
$a="$x/evidence"
New-Item $a -ItemType Directory -Force | Out-Null
$base='C:\Users\matma\Documents\Claude\kamion'
$env:KAMION_ARTIFACTS_DIR=$a
$env:PYTHONUTF8='1'
$imp="$x/scripts/import-region.ps1"
(Get-Content scripts/import-region.ps1 -Raw).Replace('uv run --project (Join-Path $RepoRoot ''tools/worldgen'') python',"'$base\scripts\cli-jobs\wgpy.cmd'") | Set-Content $imp
function Wait-PhoneRun {while(Test-Path "$base/artifacts/locks/PHONE_RUN"){Start-Sleep -Seconds 60}}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $n
if($LASTEXITCODE){throw 'heavy'}
try{
 Wait-PhoneRun
 if(!$env:IZABELIN_RENDER_ONLY){ pwsh $imp -Region $r -BuildTarget Win64 -MaterialTier High *> "$a/import.txt"
 Get-Content "$a/import.txt" -Tail 10
 if($LASTEXITCODE){throw 'import'}}
 foreach($phase in 'przed','po'){foreach($sky in 'clear','overcast'){
 Wait-PhoneRun
 pwsh "$x/scripts/visual-qa.ps1" -BuildTarget Win64 -Scene "World_${r}_High" -Tier High -Lighting $sky -OutputDir "$a/$phase-$sky" *> "$a/$phase-$sky.txt"
 Get-Content "$a/$phase-$sky.txt" -Tail 5
 }
}}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $n}



