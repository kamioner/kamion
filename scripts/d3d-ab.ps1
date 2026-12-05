# D3D11 vs D3D12 (DRAFT-d3d11 §4): pc-metrics High60 (klasa zalecany) i bez limitu, przeplatane, + cykle start/wyjście.
param([Parameter(Mandatory)][string]$Exe, [int]$Reps = 2, [int]$QuitCycles = 3, [string]$Repo = 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build', [string]$Out = 'C:\Users\matma\Documents\Claude\kamion\artifacts\d3d-ab')
$A = (New-Item -ItemType Directory -Force -Path $Out -ErrorAction Stop).FullName
$st = "$A\d3d-ab.status"
function Log($m) {
    "$(Get-Date -f s) $m" | Out-File -LiteralPath "$A\d3d-ab.log" -Append -ErrorAction Stop
    "RUNNING $m" | Out-File -LiteralPath $st -ErrorAction Stop
}
function Busy { @(Get-Process Unity, Kamion -ErrorAction SilentlyContinue).Count }
# Kody pomiarów pc-metrics trafiają do dziennika niezależnie od wyniku cykli wyjścia.
$PSNativeCommandUseErrorActionPreference = $false
try {
    Set-Location -LiteralPath $Repo -ErrorAction Stop
    for ($r = 1; $r -le $Reps; $r++) {
        foreach ($api in @('d3d12', 'd3d11')) {
            foreach ($cfg in @(@{n = 'high60'; fps = 60; cls = 'zalecany'}, @{n = 'uncapped'; fps = 1000; cls = ''})) {
                $label = "$api-$($cfg.n)-r$r"
                $pre = Busy
                $args = @('-NoProfile', '-File', 'scripts/pc-metrics.ps1', '-Exe', $Exe, '-Scene', 'knyszyn', '-Tier', 'High', '-Fps', $cfg.fps,
                    '-VSync', '0', '-Width', '1920', '-Height', '1080', '-DurationSeconds', '90', '-Label', $label,
                    '-OutDir', "$A\$label", '-Extra', "force-$api,stream=1,autopilot=route,speed=50")
                if ($cfg.cls) { $args += @('-Class', $cfg.cls) }
                pwsh @args *> "$A\$label.out"
                $c = $LASTEXITCODE
                $post = @(Get-Process Unity -ErrorAction SilentlyContinue).Count
                Log "$label exit=$c unity_before=$pre unity_after=$post"
            }
        }
    }
    $passed = 0
    $failed = 0
    foreach ($api in @('d3d12', 'd3d11')) {
        for ($i = 1; $i -le $QuitCycles; $i++) {
            $label = "$api-quit$i"
            $log = Join-Path $A "$label.log"
            $ec = 'unavailable'
            $crash = $false
            $reasons = @()
            try {
                if (Test-Path -LiteralPath $log -ErrorAction Stop) {
                    $log = Join-Path $A "$label-$([guid]::NewGuid()).log"
                }
                $p = Start-Process $Exe -ArgumentList "-force-$api", '-scene', 'knyszyn', '-screen-width', '1920', '-screen-height', '1080', '-screen-fullscreen', '0', '-quit_t', '30', '-logFile', ('"{0}"' -f $log) -PassThru -ErrorAction Stop
                $null = $p.Handle
                if ($p.WaitForExit(180000)) {
                    $ec = $p.ExitCode
                    if ($ec -ne 0) { $reasons += "player-exit:$ec" }
                } else {
                    $ec = 'timeout'
                    $reasons += 'timeout'
                    $p.Kill()
                }

                if (Test-Path -LiteralPath $log -PathType Leaf -ErrorAction Stop) {
                    $crash = [bool](Select-String -LiteralPath $log -Pattern 'Crash!!!|Received signal|Device failed|887a|access violation' -Quiet -ErrorAction Stop)
                    if ($crash) { $reasons += 'crash-marker' }
                } else {
                    $reasons += 'missing-log'
                }
            } catch {
                $reasons += "error: $($_.Exception.Message)"
            }

            $result = "$label exit=$ec crashMarker=$crash log=$log"
            if ($reasons.Count) {
                $failed++
                Log "$result result=FAIL reason=$($reasons -join ', ')"
            } else {
                $passed++
                Log "$result result=PASS"
            }
            Start-Sleep 5
        }
    }
    Log "quit cycles passed=$passed/$($passed + $failed) failed=$failed"
} catch {
    Log "ERROR $_"
    "D3D_DONE error" | Out-File -LiteralPath $st
    exit 1
}

if ($failed) {
    "D3D_DONE error" | Out-File -LiteralPath $st
    exit 1
}
"D3D_DONE" | Out-File -LiteralPath $st
exit 0
