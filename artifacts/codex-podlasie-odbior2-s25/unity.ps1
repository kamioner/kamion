param([string[]]$Only)
$ErrorActionPreference='Stop'
. ./scripts/env.ps1
$job='codex-podlasie-odbior2-s25'
$base='C:\Users\matma\Documents\Claude\kamion'
$proof=Join-Path $base "artifacts/$job"
$env:KAMION_ARTIFACTS_DIR=$proof
$shadow=Join-Path $RepoRoot 'artifacts/read-podlasie'
New-Item $shadow -ItemType Directory -Force | Out-Null
foreach($name in 'art-source','tools','scripts','game'){
 $target="$RepoRoot/$name"
 if(!(Test-Path "$shadow/$name")){New-Item "$shadow/$name" -ItemType Junction -Target $target | Out-Null}
}
$sample=Get-Content "$PSScriptRoot/sample.txt"
foreach($id in $sample){
 $source="$base/artifacts/produkty-podlasie/$id/Data"
 $region="$shadow/Data/Regions/$id"
 New-Item $region,"$shadow/Data/raw/derived" -ItemType Directory -Force|Out-Null
 Get-ChildItem "Data/Regions/$id" -File|Copy-Item -Destination $region
 foreach($rel in "Regions/$id/generated","raw/derived/$id"){
  $source="$base/artifacts/produkty-podlasie/$id/Data"
  if(!(Test-Path "$source/$rel")){$source="$base/artifacts/produkty-podlasie/$id/stage/Data"}
  if(!(Test-Path "$shadow/Data/$rel")){New-Item "$shadow/Data/$rel" -ItemType Junction -Target "$source/$rel"|Out-Null}
 }
}
$editor='game/Assets/_Project/Editor/Build/EditorTools.cs'
$import='game/Assets/_Project/World/Import/RegionImporter.cs'
$orig=@{}
foreach($file in $editor,$import){$orig[$file]=[IO.File]::ReadAllBytes((Resolve-Path $file))}
function Wait-PhoneFree {while(Test-Path "$base/artifacts/locks/PHONE_RUN"){Start-Sleep 60}}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $job
if($LASTEXITCODE){throw 'heavy'}
try{
 $env:PODLASIE_QA=$shadow
 (Get-Content $editor -Raw).Replace('public static string RepoRoot =>','public static string RepoRoot => System.Environment.GetEnvironmentVariable("PODLASIE_QA") ??') | Set-Content $editor
 (Get-Content $import -Raw).Replace('Game.Editor.Setup.BuildScenes.Apply();','// No build settings changes in acceptance.') | Set-Content $import
 foreach($suffix in ($sample -replace '^podlaskie-','')){
  if($Only -and $suffix -notin $Only){continue}
  if(@('High-clear','High-overcast','Low-clear','Low-overcast' | Where-Object {!(Test-Path "$proof/$suffix/$_/stats.txt") -or !(Get-ChildItem "$proof/$suffix/$_/*.png")}).Count -eq 0){continue}
  pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $job
  if($LASTEXITCODE){throw 'heavy'}
  $i="podlaskie-$suffix"
  $log="$proof/$suffix-import.log"
  Wait-PhoneFree
  $code=Invoke-UnityBatch -LogFile $log -BuildTarget Win64 -Arguments @('-executeMethod','Game.World.Import.RegionImporter.ImportBatch','-region',$i,'-tiers','Low,High','-materialTier','High','-cityBudget','B')
  if($code -or !(Select-String -Path $log -SimpleMatch 'IMPORT_RESULT: OK' -Quiet)){
   Get-Content $log -Tail 10
   if(Select-String -Path $log -Pattern 'error CS|license activation failed|compilation failed' -Quiet){throw 'Unity'}
   continue
  }
  foreach($tier in 'High','Low'){
   $scene="World_$i"
   if($tier -eq 'High'){$scene+='_High'}
   foreach($weather in 'clear','overcast'){
    Wait-PhoneFree
    $dir="$proof/$suffix/$tier-$weather"
    pwsh scripts/visual-qa.ps1 -Scene $scene -BuildTarget Win64 -Tier $tier -Lighting $weather -Pc -Width 1920 -Height 1080 -OutputDir $dir *> "$proof/$suffix-$tier-$weather.log"
    Write-Host "$suffix $tier $weather exit $LASTEXITCODE"
   }
  }
 }
}finally{
 git checkout -- game/ProjectSettings/QualitySettings.asset
 foreach($file in $editor,$import){[IO.File]::WriteAllBytes((Resolve-Path $file),$orig[$file])}
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $job
}




