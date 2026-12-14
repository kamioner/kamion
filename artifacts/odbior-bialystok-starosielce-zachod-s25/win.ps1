param([switch]$SkipImport)
$ErrorActionPreference='Stop'
$r='bialystok-starosielce-zachod'
$n="odbior-$r-s25"
$b='C:/Users/matma/Documents/Claude/kamion'
$s="$PSScriptRoot/run"
$env:PYTHONUTF8=1
function Wait-Phone {while(Test-Path "$b/artifacts/locks/PHONE_RUN"){Start-Sleep -Seconds 60}}
if(!(Test-Path "$s/Data/raw/derived/$r/world/chunk_0_0.glb") -or !(Test-Path "$s/Data/Regions/$r/route_start.json")){throw 'Brak świata lub trasy'}
$source=Get-Content scripts/import-region.ps1 -Raw
$source=$source.Replace("& uv run --project (Join-Path `$RepoRoot 'tools/worldgen') python ", "& '$b/scripts/cli-jobs/wgpy.cmd' -B ").Replace("& uv run --project (Join-Path `$RepoRoot 'tools/worldgen') ", "& '$b/scripts/cli-jobs/wgpy.cmd' -B ")
if($source -match '& uv run'){throw 'Sprawdź wywołania generatora'}
Set-Content "$s/scripts/import-wg.ps1" $source
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $n
if($LASTEXITCODE){throw 'heavy'}
try {
 Push-Location $s
 if(!$SkipImport){
 Wait-Phone
 pwsh scripts/import-wg.ps1 -Region $r -MaterialTier High -BuildTarget Win64 *> "$PSScriptRoot/import.log"
 Get-Content "$PSScriptRoot/import.log" -Tail 10
 if($LASTEXITCODE){throw 'import'}
 }
 $scene=(Get-ChildItem "game/Assets/_Generated/World/$r/*_High.unity").BaseName
 if(!$scene){throw 'Brak sceny High'}
 foreach($l in 'clear','overcast'){
 Wait-Phone
 pwsh scripts/visual-qa.ps1 -Scene $scene -BuildTarget Win64 -Tier High -Pc -Lighting $l -OutputDir "$PSScriptRoot/$l" *> "$PSScriptRoot/$l.log"
 Get-Content "$PSScriptRoot/$l.log" -Tail 6
 }
} finally {
 Pop-Location
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $n
}
