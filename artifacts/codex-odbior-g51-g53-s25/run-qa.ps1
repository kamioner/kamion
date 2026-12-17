$ErrorActionPreference='Stop'
. ./scripts/env.ps1
$n='codex-odbior-g51-g53-s25'
$d=$PSScriptRoot
$phone='C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'
function Wait-PhoneFree {while(Test-Path $phone){Start-Sleep 60}}
$steps='Compile','przed-clear','przed-overcast','truck','EditMode','PlayMode','po-clear','po-overcast'
Wait-PhoneFree
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $n
if($LASTEXITCODE){throw 'slot'}
try{
foreach($step in $steps){
if($args.Count -and $step -notin $args){continue}
$sha=git rev-parse HEAD
$log="$d/$step.log"
Wait-PhoneFree
if($step -match '-'){
pwsh scripts/visual-qa.ps1 -Scene DrivingLab -BuildTarget Win64 -Pc -Tier High -Width 960 -Height 540 -Lighting ($step.Split('-')[1]) -OutputDir "$d/$step"
$c=$LASTEXITCODE
Copy-Item (Get-ChildItem "$LogsDir/visual-qa-DrivingLab-*.log"|Sort-Object LastWriteTime -Descending|Select-Object -First 1).FullName $log
}elseif($step -like '*Mode'){
$c=Invoke-UnityBatch -LogFile $log -BuildTarget Win64 -NoQuit -Arguments @('-runTests','-testPlatform',$step,'-testResults',"$d/$step.xml")
}else{
$params=@()
if($step -eq 'truck'){$params=@('-executeMethod','Game.Editor.Setup.TruckAssetBuilder.BuildBatch')}
$c=Invoke-UnityBatch -LogFile $log -BuildTarget Win64 -NoGraphics -Arguments $params
}
"$step $sha $c"|Tee-Object -Append -FilePath "$d/runs.txt"
foreach($p in 'game/Assets/_Project/Rendering/Settings/Lighting/M_Sky.mat','game/ProjectSettings/QualitySettings.asset','game/ProjectSettings/ProjectSettings.asset'){if(git diff --name-only -- $p){git checkout -- $p}}
$next=$steps[[array]::IndexOf($steps,$step)+1]
$command=if($next){"pwsh artifacts/$n/run-qa.ps1 $next"}else{"Get-Content artifacts/$n/runs.txt"}
Add-Content STATUS.md "`nD107 $step • Win64 $sha exit $c • artifacts/$n/$step.log`nNastępnie: $command"
git add STATUS.md
git commit -m "wip(odbior): $step Win64 exit $c"
if($step -eq 'Compile' -and $c){break}
}
}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $n}

