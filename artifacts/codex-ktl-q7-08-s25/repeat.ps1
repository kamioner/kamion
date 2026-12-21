$ErrorActionPreference='Stop'
$id='codex-ktl-q7-08-s25'
$out=(Resolve-Path "artifacts/$id").Path
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $id
if($LASTEXITCODE){throw 'slot'}
try {
 foreach($run in 'repeat1','repeat2'){
  while(Test-Path ../../../artifacts/locks/PHONE_RUN){Start-Sleep 60}
  $dir="$out/$run"
  New-Item -ItemType Directory -Force $dir | Out-Null
  $process=Start-Process artifacts/codex-ktl-odbior-unity-s25/player/Probe.exe -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -ktl 1 -ktlDir $out/input -review $dir -logFile $dir/player.log -drive -warmKtl" -Wait -PassThru -NoNewWindow
  if($process.ExitCode){throw $run}
  Get-Content $dir/gate.txt,$dir/stream.txt
 }
}finally{pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $id}
