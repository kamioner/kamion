param([string]$Exe, [int]$RunSeconds = 4800, [string]$Scene = 'bialystok-industrial-c', [int]$AfterTykocinSeconds = 600, [string]$Tag = 'corridor')
$env:Path=[Environment]::GetEnvironmentVariable('Path','Machine')+';'+[Environment]::GetEnvironmentVariable('Path','User')
Set-Location C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build
$fb='artifacts\full-build-5-s24'; $st="$fb\$Tag.status"
"start $(Get-Date -Format s) exe=$Exe scene=$Scene run=$RunSeconds" | Set-Content $st
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner full-build-5-s24 | Out-Null
"slot $(Get-Date -Format s)" | Add-Content $st
$t0 = Get-Date
# watcher: close player $AfterTykocinSeconds after the route enters the tykocin tile (arrival needs ~420 s from dw671-07)
$watch = Start-Job -ArgumentList $t0, $AfterTykocinSeconds, (Resolve-Path 'artifacts\logs').Path, (Resolve-Path $st).Path -ScriptBlock {
  param($t0, $after, $logs, $st)
  # live player log = artifacts\logs\win-run-<ts>.log (build-windows.ps1 -logFile); copied to runs\<ts>\player.log only after exit
  $log = $null
  while (-not $log) { Start-Sleep 10; $f = Get-ChildItem $logs -Filter 'win-run-*.log' | ? { $_.CreationTime -ge $t0 } | Sort CreationTime | Select -Last 1; if ($f) { $log = $f.FullName } }
  "watching $log" | Add-Content $st
  while ($true) {
    Start-Sleep 15
    if ((Select-String $log -Pattern '\[NAV\] status t=\d+s tile=tykocin ' -Quiet -ErrorAction SilentlyContinue)) { break }
    if (-not (Get-Process Kamion -ErrorAction SilentlyContinue)) { return }
  }
  "tykocin entered $(Get-Date -Format s) -> close in $after s" | Add-Content $st
  Start-Sleep $after
  Get-Process Kamion -ErrorAction SilentlyContinue | % { $_.CloseMainWindow() | Out-Null }
  "WM_CLOSE sent $(Get-Date -Format s)" | Add-Content $st
}
& ./scripts/build-windows.ps1 -SkipBuild -Exe $Exe -Run -Scene $Scene -Tier High -Fps 60 -Autopilot route -Speed 50 -RunSeconds $RunSeconds -ShotSeconds 20 -ExtraPlayerArgs @('-stream','1','-route_to','tykocin','-shot_every','10','-nav_log','5') *> "$fb\$Tag-run.log"
"run exit=$LASTEXITCODE secs=$([int]((Get-Date)-$t0).TotalSeconds) $(Get-Date -Format s)" | Add-Content $st
Stop-Job $watch -ErrorAction SilentlyContinue; Remove-Job $watch -Force -ErrorAction SilentlyContinue
pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner full-build-5-s24 | Out-Null
"done $(Get-Date -Format s)" | Add-Content $st
