param([int]$from=0,[switch]$FixedPhotos)
$ErrorActionPreference='Stop'
. ./scripts/env.ps1
$id='codex-ktl-q8-08-s25'
$out=(Resolve-Path "artifacts/$id").Path
$env:KTL_INPUT=$env:KTL_PROFILE_INPUT=(Resolve-Path artifacts/codex-ktl-q8-08-s25/input).Path
$env:KTL_Q509_DIR=(Resolve-Path ../../../artifacts/codex-ktl-q5-07-s25/candidate).Path
$env:KTL_OUT=$out
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $id
if($LASTEXITCODE){throw 'slot'}
try {
function Invoke-LabStage($index,$key,$flags){
 if($index -lt $from){return}
 while(Test-Path ../../../artifacts/locks/PHONE_RUN){Start-Sleep 60}
 if(Test-Path game/Temp/UnityLockfile){throw 'locked'}
 $log=if($FixedPhotos){"$out/fixed-$key.log"}else{"$out/$key.log"}
 $process=Start-Process $UnityExe -ArgumentList "-batchmode -buildTarget Win64 -projectPath $PWD/game -logFile $log $flags" -Wait -PassThru -WindowStyle Hidden
 "$key $($process.ExitCode)"
 if($process.ExitCode){Select-String -Path $log -Pattern 'error CS|Exception|IMPORT_RESULT|error :' |Select-Object -Last 8;if($key -notmatch 'Mode'){throw $key}}
}
$i=0
foreach($region in 'dw678-11','knyszyn-w'){Invoke-LabStage $i $region "-quit -executeMethod Game.World.Import.RegionImporter.ImportBatch -region $region -tiers High -materialTier Medium -cityBudget B";$i++}
Invoke-LabStage 2 trees '-quit -executeMethod TileLab.LabBuild.BakeTrees'
foreach($mode in 'EditMode','PlayMode'){$i++;Invoke-LabStage $i $mode "-runTests -testPlatform $mode -testFilter Ktl -testResults $out/$mode.xml"}
Invoke-LabStage 5 build '-quit -executeMethod TileLab.LabBuild.Review'
foreach($run in 'cold','drive','repeat2','repeat3','photos','seams'){
 if($FixedPhotos -and $run -ne "photos"){continue}
 $dir=if($FixedPhotos){"$out/fixed/photos"}else{"$out/$run"}
 New-Item -ItemType Directory -Force $dir | Out-Null
 $flags=@{cold='-drive';drive='-drive -warmKtl';repeat2='-drive -warmKtl';repeat3='-drive -warmKtl';photos='';seams='-drive -seams'}[$run]
 while(Test-Path ../../../artifacts/locks/PHONE_RUN){Start-Sleep 60}
 $process=Start-Process artifacts/codex-ktl-odbior-unity-s25/player/Probe.exe -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -ktl 1 -ktlDir $env:KTL_INPUT -review $dir -logFile $dir/player.log $flags" -PassThru -WindowStyle Hidden -Wait
 if(!$process.WaitForExit(600000)){Stop-Process -Id $process.Id;throw "timeout $run"}
 "$run $($process.ExitCode)"
}
}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $id}


