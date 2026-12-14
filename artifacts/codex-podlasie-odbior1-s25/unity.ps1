param([string[]]$Only)
$ErrorActionPreference='Stop'
. ./scripts/env.ps1
$job='codex-podlasie-odbior1-s25'
$base='C:\Users\matma\Documents\Claude\kamion'
$proof=Join-Path $RepoRoot "artifacts/$job"
$env:KAMION_ARTIFACTS_DIR=$proof
$shadow=Join-Path $RepoRoot 'artifacts/read-podlasie'
New-Item $shadow -ItemType Directory -Force | Out-Null
foreach($name in 'Data','art-source','tools','scripts','game'){
 $target=if($name -eq 'Data'){"$base/artifacts/$job/produkty/Data"}else{"$RepoRoot/$name"}
 if(!(Test-Path "$shadow/$name")){New-Item "$shadow/$name" -ItemType Junction -Target $target | Out-Null}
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
 foreach($suffix in '104-096','104-095','105-095','105-094','105-093','106-093','106-092','106-091'){
  if($Only -and $suffix -notin $Only){continue}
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
 foreach($file in $editor,$import){[IO.File]::WriteAllBytes((Resolve-Path $file),$orig[$file])}
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $job
}

