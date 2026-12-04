<#
.SYNOPSIS
  PC measurement run (ADR 0266): start the Windows player with -metrics, sample process RAM / VRAM while it runs,
  collect frames.csv / memory.csv / run.json / screen.png / Player.log and build the report (tools/pcperf/pc_metrics.py).
  Desktop counterpart of scripts/device-metrics.ps1.
.EXAMPLE
  pwsh scripts/pc-metrics.ps1 -Exe artifacts/win/kamion-<ver>-<sha>-regions/Kamion.exe                  # Boot scene, 90 s, no budget
  pwsh scripts/pc-metrics.ps1 -Exe <exe> -Scene knyszyn-w -Tier High -Fps 60 -Width 1920 -Height 1080 -Class zalecany
  pwsh scripts/pc-metrics.ps1 -Exe <exe> -Scene knyszyn-w -Tier Low -Fps 30 -Class min -DurationSeconds 1800      # 30 min (Etap 5), D74 min = Low 1080p30
  pwsh scripts/pc-metrics.ps1 -Exe <exe> -Scene knyszyn-w -Tier Low -Fps 30 -VSync 0 -Width 1920 -Height 1080 -Class min       # D76 emulation on RTX 5070
  pwsh scripts/pc-metrics.ps1 -Exe <exe> -Scene DrivingLab -Extra autopilot=circle50,speed=40,trailer=40 -Fps 240 -VSync 0   # uncapped headroom
.NOTES
  Output: artifacts/pc/<machine>/<ts>/ (pc-report.md / .json; exit code of the parser: 0 in budget, 1 over budget, 2 invalid).
  -NoParse returns 0 when the player exits successfully and writes run.json, or 2 for a player error, timeout or missing run.json.
  Use a new or empty -OutDir for each attempt. A reservation file remains even after an interrupted start.
  This script only takes the path to an already built .exe - building is scripts/build-windows.ps1 (ADR 0261), whose output
  is artifacts/win/kamion-<version>-<sha>[-low][-regions][-dev]/Kamion.exe. The region must be in that build (-Regions).
  Do not pass the DesktopAutoShot arguments (-shot / -quit_t) here: the recorder quits the player itself after
  -metricsSeconds and writes screen.png. Without -Tier / -Fps a desktop player starts at High / 60 fps (ADR 0261), so
  for the "min" class pass -Tier Low -Fps 30 or the parser reports a context mismatch.
  Rules (docs/03): player only (never the editor), window in focus for the whole run, nothing else rendering on the machine,
  same machine + same route for before/after comparisons. The developer RTX 5070 machine is a measuring machine, NOT the
  reference PC (ADR 0260). D76: for classes min / zalecany it counts as an EMULATION (tools/pcperf/budgets/pc-machines.json,
  read by the parser by default) when the run matches the method: 1920x1080 fullscreen (borderless/exclusive), tier Low/High,
  -Fps 30/60, -VSync 0. Then pc-report says measurement_kind=emulation and can pass the gate with the "EMULACJA (D76)" note;
  any other setup is "informational".
#>
param(
    [Parameter(Mandatory = $true)] [string]$Exe,
    [string]$Scene = '',
    [ValidateSet('', 'Low', 'Medium', 'High', 'Ultra')] [string]$Tier = '',
    [int]$Fps = 0,
    [int]$Width = 1920,
    [int]$Height = 1080,
    [ValidateSet('borderless', 'exclusive', 'windowed')] [string]$WindowMode = 'borderless',
    [int]$DurationSeconds = 90,
    [int]$WarmupSeconds = 5,
    [ValidateSet('', 'boot', 'region')] [string]$Start = '',
    [ValidateRange(-1, 1)] [int]$VSync = -1,
    # Budget class from tools/pcperf/budgets/pc-budgets.json (min | zalecany | wysoki); empty = numbers only.
    [string]$Class = '',
    [switch]$AllowContextMismatch,
    [string]$Label = '',
    # Extra game launch arguments "key=value" -> "-key value" (e.g. autopilot=circle50,speed=40, rq_msaa=1).
    [string[]]$Extra = @(),
    # Max wait for the region before the player gives up (player exit code 3).
    [int]$StartupTimeoutSeconds = 300,
    [int]$SampleSeconds = 1,
    [switch]$NoNvidiaSmi,
    [switch]$NoParse,
    [switch]$NoSysload,           # ADR 0333: skip scripts/sysload-sampler.ps1 (-> sysload.csv, pacing.json)
    [string]$OutDir = '',
    # Optional Single-mode transitions in the measurement window, recorded as Unity scene names.
    [string[]]$TransitionScenes = @()
)
$ErrorActionPreference = 'Stop'
if ([Console]::IsOutputRedirected -or [Console]::IsErrorRedirected) {
    # Keep captured diagnostics in UTF-8 even on a legacy Windows console code page.
    [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
}
. "$PSScriptRoot/env.ps1"

$exePath = (Resolve-Path -LiteralPath $Exe).Path
if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) { throw "player not found: $Exe" }
$procName = [IO.Path]::GetFileNameWithoutExtension($exePath)
if (Get-Process -Name $procName -ErrorAction SilentlyContinue) {
    throw "$procName is already running - close it first (one player per measurement)"
}

$ts = Get-Timestamp
$machine = ($env:COMPUTERNAME -replace '[^A-Za-z0-9_-]', '_')
if (-not $OutDir) { $OutDir = Join-Path $ArtifactsDir "pc/$machine/$ts" }
$OutDir = [IO.Path]::TrimEndingDirectorySeparator($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir))

# --- launch arguments ----------------------------------------------------------------------------------------------
. "$PSScriptRoot/pc-metrics-run.ps1"
$argv = @(Get-PcMetricsLaunchArguments -OutDir $OutDir -Scene $Scene -Tier $Tier -Fps $Fps `
    -Width $Width -Height $Height -WindowMode $WindowMode -DurationSeconds $DurationSeconds `
    -WarmupSeconds $WarmupSeconds -StartupTimeoutSeconds $StartupTimeoutSeconds `
    -Label $Label -Class $Class -Start $Start -VSync $VSync -Extra $Extra)
$identity = Get-PcMetricsBuildIdentity $exePath
$meta = [ordered]@{
    tool = 'scripts/pc-metrics.ps1'; adr = '0266'; timestamp = $ts; machine = $machine
    exe = $exePath; exeSha256 = $identity.exeSha256; arguments = $argv; class = $Class
    transitionScenes = $TransitionScenes
    gitSha = (Get-GitShortSha); buildGitSha = $identity.buildGitSha; contentHash = $identity.contentHash
}

# --- run + sample process memory / VRAM ----------------------------------------------------------------------------
$nvsmi = $null
if (-not $NoNvidiaSmi) { $nvsmi = Get-Command nvidia-smi -ErrorAction SilentlyContinue }
# Quote arguments with spaces (Start-Process joins the array with spaces).
$argLine = ($argv | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }) -join ' '
$outDirConflict = "Measurement output '$OutDir' is already occupied; use a fresh -OutDir."
if (Test-Path -LiteralPath $OutDir -PathType Leaf) { throw $outDirConflict }
[IO.Directory]::CreateDirectory($OutDir) | Out-Null
if (Get-ChildItem -LiteralPath $OutDir -Force | Select-Object -First 1) { throw $outDirConflict }
# CreateNew also rejects a concurrent wrapper that observed the same empty directory.
$reservation = Join-Path $OutDir '.pc-metrics-run'
try {
    [IO.File]::Open($reservation, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write).Dispose()
} catch [IO.IOException] {
    if (Test-Path -LiteralPath $reservation) { throw $outDirConflict }
    throw
}
Write-Host "== pc-metrics -> $OutDir"
Write-Host "start: $exePath $argLine"
$meta.playerLaunchUtc = [DateTime]::UtcNow.ToString('o', [Globalization.CultureInfo]::InvariantCulture)
$p = Start-Process -FilePath $exePath -ArgumentList $argLine -PassThru
$null = $p.Handle  # Retain ExitCode even when the player ends before the first sample.
$probe = $null
if (-not $NoSysload) {
    $probe = Start-Process pwsh -ArgumentList @('-NoProfile', '-File', ('"{0}"' -f (Join-Path $PSScriptRoot 'sysload-sampler.ps1')),
        '-GamePid', "$($p.Id)", '-OutDir', ('"{0}"' -f $OutDir)) -PassThru -WindowStyle Hidden
}
$t0 = Get-Date
$meta.processSampleOriginUtc = $t0.ToUniversalTime().ToString('o', [Globalization.CultureInfo]::InvariantCulture)
$deadline = $t0.AddSeconds($DurationSeconds + $StartupTimeoutSeconds + 60)
$rows = [System.Collections.Generic.List[string]]::new()
$rows.Add('t_s,working_set_mb,private_mb,gpu_dedicated_mb,gpu_shared_mb,gpu_temp_c,gpu_util_pct')
$inv = [Globalization.CultureInfo]::InvariantCulture
$timedOut = $false
while (-not $p.HasExited) {
    if ((Get-Date) -gt $deadline) { $timedOut = $true; Write-Warning 'player did not finish in time - killing'; $p.Kill(); break }
    try {
        $p.Refresh()
        $ws = $p.WorkingSet64 / 1MB; $priv = $p.PrivateMemorySize64 / 1MB
        # Sampling cost: one CIM query (+ nvidia-smi) per second on the same machine - small but not zero; keep it identical
        # for before/after comparisons (use -SampleSeconds 5 for long runs).
        # GPU memory per process: WMI class of the "GPU Process Memory" counter set (names not localized, unlike Get-Counter
        # paths on a Polish Windows). Instances are pid_<pid>_luid_..._phys_N - summed over adapters. UNVERIFIED on the target PC.
        $ded = $null; $shr = $null
        $gpuMem = Get-CimInstance -ClassName Win32_PerfFormattedData_GPUPerformanceCounters_GPUProcessMemory -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -like "pid_$($p.Id)_*" }
        if ($gpuMem) {
            $ded = (($gpuMem | Measure-Object -Property DedicatedUsage -Sum).Sum) / 1MB
            $shr = (($gpuMem | Measure-Object -Property SharedUsage -Sum).Sum) / 1MB
        }
        $temp = ''; $util = ''
        if ($nvsmi) {
            $q = & $nvsmi.Source --query-gpu=temperature.gpu,utilization.gpu --format=csv,noheader,nounits 2>$null | Select-Object -First 1
            if ($q) { $parts = $q -split ',\s*'; $temp = $parts[0].Trim(); $util = $parts[1].Trim() }
        }
        $t = ((Get-Date) - $t0).TotalSeconds
        $f = { param($x) if ($null -eq $x) { '' } else { ([double]$x).ToString('F1', $inv) } }
        $rows.Add(('{0},{1},{2},{3},{4},{5},{6}' -f $t.ToString('F2', $inv), (& $f $ws), (& $f $priv), (& $f $ded), (& $f $shr), $temp, $util))
    } catch {
        if (-not $p.HasExited) { Write-Warning "sample failed: $($_.Exception.Message)" }
    }
    Start-Sleep -Seconds $SampleSeconds
}
$p.WaitForExit()
$meta.playerExitObservedUtc = [DateTime]::UtcNow.ToString('o', $inv)
if ($probe) { $null = $probe.WaitForExit(15000) }
$playerExit = if ($timedOut) { -1 } else { $p.ExitCode }
$rows | Set-Content -LiteralPath (Join-Path $OutDir 'process.csv') -Encoding utf8NoBOM
$meta.playerExitCode = $playerExit
$meta.playerTimedOut = $timedOut
$meta.wallSeconds = [Math]::Round(((Get-Date) - $t0).TotalSeconds, 1)
$meta.processSamples = $rows.Count - 1
$meta | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $OutDir 'pc-metrics-meta.json') -Encoding utf8NoBOM
Write-Host "player exit $playerExit after $($meta.wallSeconds) s; process samples $($meta.processSamples)"

foreach ($f in 'run.json', 'frames.csv', 'memory.csv') {
    if (-not (Test-Path -LiteralPath (Join-Path $OutDir $f))) { Write-Warning "missing $f (player exit $playerExit) - see Player.log" }
}
if ($timedOut) {
    Write-Warning 'player: wrapper timeout'
} elseif ($playerExit -eq 3) {
    Write-Warning 'player: region did not load within the startup timeout (-scene name? scene in this build?)'
} elseif ($playerExit -ne 0) {
    Write-Warning "player: process failed (playerExitCode=$playerExit) - see Player.log"
}
if (-not (Test-Path -LiteralPath (Join-Path $OutDir 'run.json') -PathType Leaf)) { exit 2 }
if ($NoParse) {
    if ($timedOut -or $playerExit -ne 0) { exit 2 }
    exit 0
}

# --- report ----------------------------------------------------------------------------------------------------------
$parser = Join-Path $RepoRoot 'tools/pcperf/pc_metrics.py'
$pargs = @('run', '--no-project', 'python', $parser, $OutDir)
if ($Class) { $pargs += @('--class', $Class) }
if ($AllowContextMismatch) { $pargs += '--allow-context-mismatch' }
& uv @pargs
$code = $LASTEXITCODE
if (Test-Path -LiteralPath (Join-Path $OutDir 'sysload.csv')) {
    # ADR 0333: slow frames split into clean / contended seconds (informational, does not change the exit code).
    & uv run --no-project python (Join-Path $RepoRoot 'tools/pcperf/pacing_attribution.py') $OutDir --json (Join-Path $OutDir 'pacing.json')
}
Write-Host "report: $(Join-Path $OutDir 'pc-report.md') (exit $($code): 0 in budget / 1 over budget / 2 invalid)"
exit $code
