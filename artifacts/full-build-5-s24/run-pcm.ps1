param([string]$exe)
$env:Path=[Environment]::GetEnvironmentVariable('Path','Machine')+';'+[Environment]::GetEnvironmentVariable('Path','User')
Set-Location C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build
$fb='artifacts\full-build-5-s24'; $st="$fb\pcm.status"
"start $(Get-Date -Format s)" | Set-Content $st
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner full-build-5-s24 | Out-Null
function Busy { (Get-Process | ? { $_.ProcessName -match '^(Unity|python|pytest|blender|codex|vibe)$' } | % ProcessName) -join ',' }
function Cpu { (Get-CimInstance Win32_Processor | Measure LoadPercentage -Average).Average }
"slot $(Get-Date -Format s) cpu=$(Cpu) busy=[$(Busy)]" | Add-Content $st
& ./scripts/pc-metrics.ps1 -Exe $exe -Scene knyszyn-w -Tier High -Fps 60 -Width 1920 -Height 1080 -DurationSeconds 90 -Class zalecany -Label build5-zalecany *> "$fb\pc-metrics-zalecany.log"
"zalecany exit=$LASTEXITCODE cpu=$(Cpu) busy=[$(Busy)] $(Get-Date -Format s)" | Add-Content $st
Start-Sleep 20
"pre-min cpu=$(Cpu) busy=[$(Busy)]" | Add-Content $st
& ./scripts/pc-metrics.ps1 -Exe $exe -Scene knyszyn-w -Tier Low -Fps 30 -Width 1920 -Height 1080 -DurationSeconds 90 -Class min -Label build5-min *> "$fb\pc-metrics-min.log"
"min exit=$LASTEXITCODE cpu=$(Cpu) busy=[$(Busy)] $(Get-Date -Format s)" | Add-Content $st
pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner full-build-5-s24 | Out-Null
"done $(Get-Date -Format s)" | Add-Content $st
