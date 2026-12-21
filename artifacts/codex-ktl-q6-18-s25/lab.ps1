param([int]$from=0)
$ErrorActionPreference='Stop'
. ./scripts/env.ps1
$id='codex-ktl-q6-18-s25'
$out=$PSScriptRoot
$env:KTL_PROFILE_INPUT="$out/final"
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $id
if($LASTEXITCODE){throw 'slot'}
try {
function Invoke-LabStage($index,$key,$flags){
 if($index -lt $from){return}
 while(Test-Path ../../../artifacts/locks/PHONE_RUN){Start-Sleep -Seconds 60}
 if(Test-Path game/Temp/UnityLockfile){throw 'locked'}
 $log="$out/$key.log"
 $process=Start-Process $UnityExe -ArgumentList "-batchmode -buildTarget Win64 -projectPath $PWD/game -logFile $log $flags" -Wait -PassThru -WindowStyle Hidden
 "$key $($process.ExitCode)"
 if($process.ExitCode){Select-String -Path $log -Pattern 'error CS|Exception|IMPORT_RESULT|error :' |Select-Object -Last 8;if($key -ne 'PlayMode'){throw $key}}
}
$i=0
foreach($region in 'dw678-11','knyszyn-w'){Invoke-LabStage $i $region "-quit -executeMethod Game.World.Import.RegionImporter.ImportBatch -region $region -tiers High -materialTier Medium -cityBudget B";$i++}
Invoke-LabStage 2 trees '-quit -executeMethod TileLab.LabBuild.BakeTrees'
Invoke-LabStage 3 PlayMode "-runTests -testPlatform PlayMode -testFilter ProfiledSeamSupportsBothShoulders;LoadedWheelCrossesBothShoulders -testResults $out/PlayMode.xml"
Invoke-LabStage 4 build '-quit -executeMethod TileLab.LabBuild.Review'
foreach($run in 'original','final'){
 while(Test-Path ../../../artifacts/locks/PHONE_RUN){Start-Sleep -Seconds 60}
 $dir="$out/$run"
 $process=Start-Process artifacts/codex-ktl-odbior-unity-s25/player/Probe.exe -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -ktl 1 -review $dir -shoulders $dir -logFile $dir/player.log" -PassThru -Wait -WindowStyle Normal
 "$run $($process.ExitCode)"
 if($process.ExitCode){throw $run}
}
}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $id}
