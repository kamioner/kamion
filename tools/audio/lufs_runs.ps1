<#
.SYNOPSIS
  D92 / ADR 0313: cab loudness measurement runs of a Windows player (DrivingLab, autopilot, 40 t combination).
.DESCRIPTION
  Runs the player once per (sound set x scenario), records the listener mix (-audio_capture, ADR 0286; after the cab
  bus gain of ADR 0313) and measures it with pc_capture.py (BS.1770-4) + lufs_calibrate.py (ffmpeg ebur128 cross-check).
  Scenarios:
    straight = autopilot straight080 -speed 50: idle (settle), full-throttle launch 0 -> 50 km/h, hold 50, emergency stop,
               idle until quit. THE calibration scenario of D92 (whole capture integrated).
    circle   = autopilot circle50: launch, then a steady 50 km/h drive on the pad circle.
    straight80 = autopilot straight080 (default 80 km/h): the loudest regular drive - true-peak / limiter check only.
  -View cab (default) | chase: chase = exterior check (D92: exterior unchanged).
  One player at a time (take the heavy slot outside this script). Output: <OutDir>/<label>-<set>-<scenario>/
  (capture.wav, player.log, *_report.json, *_spectrogram.png, *_calib.json).
  A successful repeat gets a unique directory suffix. Reports identify capture.wav relative to their directory.
  A failed capture or analysis stops the batch. A valid calibration gain plan (code 1) is a successful measurement.
.EXAMPLE
  pwsh tools/audio/lufs_runs.ps1 -Exe artifacts/win/before/Kamion.exe -OutDir artifacts/audio-lufs-s24/before -Label before
  pwsh tools/audio/lufs_runs.ps1 -Exe ... -Label a0 -GainDb 0       # -audio_cab_gain_db override (A/B, ADR 0313)
#>
param(
    [Parameter(Mandatory)][string]$Exe,
    [Parameter(Mandatory)][string]$OutDir,
    [string]$Label = 'run',
    [string[]]$Sets = @('el', 'synth'),
    [string[]]$Scenarios = @('straight', 'circle'),
    [string]$GainDb = '',          # '' = build default (CabinLoudness constants)
    [double]$CurrentDb = 0,        # gain the build applies for the calibration print (lufs_calibrate --current-db)
    [int]$CaptureT0 = 8,
    [int]$CaptureSeconds = 62,
    [string]$Tier = 'Medium',
    [ValidateSet('cab', 'chase')] [string]$View = 'cab'
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$audio = Join-Path $repo 'tools/audio'
$exePath = (Resolve-Path -LiteralPath $Exe).Path
$runSeconds = $CaptureT0 + $CaptureSeconds + 4
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$OutDir = (Resolve-Path -LiteralPath $OutDir).Path
foreach ($set in $Sets) {
    foreach ($sc in $Scenarios) {
        $vs = if ($View -eq 'cab') { '' } else { "-$View" }
        $name = "$Label-$set-$sc$vs"
        if ($name.IndexOfAny([IO.Path]::GetInvalidFileNameChars()) -ge 0) {
            throw "LUFS $Label/$set/${sc}: invalid characters in output name"
        }
        $id = [guid]::NewGuid().ToString('N')
        $pending = Join-Path $OutDir ".pending-$id"
        $created = $false
        try {
            New-Item -ItemType Directory -Path $pending | Out-Null
            $created = $true
            $wav = Join-Path $pending 'capture.wav'
            $log = Join-Path $pending 'player.log'
            $ap = switch ($sc) {
                'straight' { @('-autopilot', 'straight080', '-speed', '50') }
                'straight80' { @('-autopilot', 'straight080') }
                default { @('-autopilot', 'circle50') }
            }
            # Start-Process joins its arguments into a command line.
            $pa = @('-screen-fullscreen', '0', '-screen-width', '1600', '-screen-height', '900', '-logFile', ('"{0}"' -f $log),
                '-quit_t', "$runSeconds", '-tier', $Tier, '-fps', '60', '-scene', 'DrivingLab', '-trailer', '40',
                '-engine_audio', $set, '-audio_capture', ('"{0}"' -f $wav), '-audio_capture_t0', "$CaptureT0",
                '-audio_capture_s', "$CaptureSeconds", '-audio_view', $View, '-audio_stats', '1') + $ap
            if ($GainDb -ne '') { $pa += @('-audio_cab_gain_db', $GainDb) }
            Write-Host "run $Label/$set/$sc : $($pa -join ' ')"
            $p = Start-Process -FilePath $exePath -ArgumentList $pa -PassThru
            try {
                $null = $p.Handle
                $timeout = $runSeconds + 90
                if (-not $p.WaitForExit($timeout * 1000)) {
                    if (-not $p.HasExited) { $p.Kill() }
                    $p.WaitForExit()
                    throw "player timed out after $timeout seconds"
                }
                if ($p.ExitCode -ne 0) { throw "player exited with code $($p.ExitCode)" }
            } finally { $p.Dispose() }
            if (-not (Test-Path -LiteralPath $wav -PathType Leaf)) { throw 'player produced no fresh capture.wav' }
            if (-not (Test-Path -LiteralPath $log -PathType Leaf)) { throw 'player produced no player.log' }

            Push-Location -LiteralPath $pending
            try {
                $segment = "all:0:$CaptureSeconds"
                $pcText = Join-Path $pending 'pc_capture.txt'
                $calibText = Join-Path $pending 'calib.txt'
                uv run --project $audio python (Join-Path $audio 'pc_capture.py') capture.wav . --label $name --seg $segment 2>&1 |
                    Out-File -LiteralPath $pcText -Encoding utf8
                $code = $LASTEXITCODE
                if ($code -ne 0) {
                    throw "pc_capture.py exited with code ${code}: $(Get-Content -LiteralPath $pcText -Tail 1)"
                }
                foreach ($file in "${name}_report.json", "${name}_spectrogram.png") {
                    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "pc_capture.py produced no $file" }
                }
                uv run --project $audio python (Join-Path $audio 'lufs_calibrate.py') capture.wav --seg $segment --current-db $CurrentDb --out . --label $name 2>&1 |
                    Tee-Object -LiteralPath $calibText
                $code = $LASTEXITCODE
                if ($code -notin 0, 1) { throw "lufs_calibrate.py exited with code $code" }
                $reportPath = "${name}_calib.json"
                if (-not (Test-Path -LiteralPath $reportPath -PathType Leaf)) {
                    throw "lufs_calibrate.py exited with code $code without a fresh report"
                }
                $report = Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json -AsHashtable
                if ($report.files.Count -ne 1 -or $report.files[0] -cne 'capture.wav' -or
                    $report.segment.name -cne 'all' -or $report.segment.t0 -ne 0 -or $report.segment.t1 -ne $CaptureSeconds -or
                    $report.plan.code -ne $code) {
                    throw "lufs_calibrate.py produced an invalid report (exit code $code)"
                }
                foreach ($field in 'delta_db', 'new_gain_db', 'predicted_lufs', 'predicted_true_peak_dbtp') {
                    $value = $report.plan[$field]
                    if (($value -isnot [long] -and $value -isnot [double]) -or -not [double]::IsFinite($value)) {
                        throw "lufs_calibrate.py produced an invalid gain plan (exit code $code, field $field)"
                    }
                }
            } finally { Pop-Location }

            $dir = Join-Path $OutDir $name
            try {
                [IO.Directory]::Move($pending, $dir)
            } catch [IO.IOException] {
                if (-not (Test-Path -LiteralPath $dir)) { throw }
                $dir = "$dir-$id"
                [IO.Directory]::Move($pending, $dir)
            }
            Write-Host "published $dir"
        } catch {
            throw "LUFS $Label/$set/${sc}: $($_.Exception.Message)"
        } finally {
            if ($created -and (Test-Path -LiteralPath $pending -PathType Container)) {
                $resolved = (Resolve-Path -LiteralPath $pending).Path
                if ([IO.Path]::GetDirectoryName($resolved) -eq $OutDir) {
                    Remove-Item -LiteralPath $resolved -Recurse -Force
                }
            }
        }
    }
}
