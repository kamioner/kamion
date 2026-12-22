<#
.SYNOPSIS
  Build the Windows x64 player in Unity batchmode (ADR 0260 / 0261) and optionally run it.
.EXAMPLE
  pwsh scripts/build-windows.ps1                                           # Boot + DrivingLab + WorldC (+ High content)
  pwsh scripts/build-windows.ps1 -Regions 'd67,knyszyn-w,dk65-monki-01'     # + region scenes (ADR 0229)
  pwsh scripts/build-windows.ps1 -RegionsFile Data/build_regions.json [-RegionsAllowMissing]
  pwsh scripts/build-windows.ps1 -SkipBuild -Run -Scene knyszyn-w -Autopilot route -Speed 50 -Fps 1000 -RunSeconds 90 -ShotSeconds 45
  pwsh scripts/build-windows.ps1 -Slot -Regions d67-full -Package [-PackageArgs '--allow-dirty']   # + tester zip (ADR 0271)
.NOTES
  Exit code 0 = everything requested succeeded. Build log: artifacts/logs/build-win-<ts>.log.
  Output: artifacts/win/kamion-<version>-<sha>[-low][-regions][-dev]/Kamion.exe + Kamion.exe.sha256 + build.json
  (file count, total size, content hash, region ids) + build-id.json + launchers (windowed; the project default is fullscreen).
  ADR 0276 (scripts/postbuild-windows.py, needs Python 3.10+ via uv / python): Kamion.exe is the same Unity stub in every
  build, so its sha256 does not identify a build; contentHash = 12 hex digits of the sha256 manifest of Kamion_Data,
  written to build-id.json next to the exe (outside the hashed folder) and shown by the player (menu, "Informacje",
  [BOOT] log). Launchers: Kamion-okno.cmd (menu) + Kamion-<region>.cmd (-scene <region>) for every region whose scene is
  in the build (after the expansion of -Regions sets / aliases / ranges, read from the build log).
  Burst debug symbols (*_DoNotShip) are moved to artifacts/win/symbols/<name>/ (crash analysis), not deleted.
  PC content: High world scenes and High vehicle material sets ship unless -WorldLow.
  -Slot takes a machine-wide Unity slot (scripts/unity-slot.ps1, waits for PHONE_RUN) and releases it afterwards.
  The first run in a checkout whose Library was imported for Android re-imports every asset for Win64 (long).
  -Run: starts the player windowed with -logFile, waits for it to quit (quit_t), prints the [BOOT]/[START]/[DIAG] lines;
  player log artifacts/logs/win-run-<run-id>.log, screenshot artifacts/win/runs/<run-id>/shot.png.
  Diagnostics are attached only when the player confirms its private output directory and writes both files.
#>
param(
    [switch]$Development,
    [switch]$ExperimentalKtl,
    [switch]$WorldLow,
    [string[]]$ExtraUnityArgs = @(),
    [switch]$SkipBuild,
    [string]$Exe = '',            # with -SkipBuild: run exactly this Kamion.exe (default: the one this commit would build)
    [string[]]$Regions = @(),     # ADR 0229
    [string]$RegionsFile = '',
    [switch]$RegionsAllowMissing,
    [switch]$Slot,
    [switch]$Package,             # ADR 0271/0276: scripts/package-windows.py on the build folder (zip for testers)
    [string[]]$PackageArgs = @(), # e.g. '--allow-dirty', '--dry-run' 
    [string]$SlotOwner = 'build-windows',
    [switch]$Run,
    [ValidateSet('', 'Low', 'Medium', 'High', 'Ultra')] [string]$Tier = '',
    [int]$Fps = 0,                # 0 = player default (60); 1000 = effectively uncapped (measurement)
    [string]$Scene = '',          # region id / alias / scene name, e.g. knyszyn-w
    [string]$Autopilot = '',      # route = follow the region start route
    [string]$Speed = '',
    [int]$Width = 1600,
    # ADR 0333: 'borderless' (= -screen-fullscreen 1 -window-mode borderless) for gate trips; windowed + another window on
    # top (no focus) gets Windows power throttling and 9x more frames > 40 ms under the same background load (A/B E7/E8).
    [ValidateSet('windowed', 'borderless')] [string]$WindowMode = 'windowed',
    [int]$Height = 900,
    [int]$RunSeconds = 60,
    [int]$ShotSeconds = 30,
    [string[]]$ExtraPlayerArgs = @(),
    [switch]$NoSysload            # ADR 0333: skip scripts/sysload-sampler.ps1 (system CPU/GPU/foreground probe -> sysload.csv)
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/env.ps1"
$ts = Get-Timestamp
$winDir = Join-Path $ArtifactsDir 'win'
New-Item -ItemType Directory -Force $LogsDir, $winDir | Out-Null

$exeArg = $Exe
$version = (Select-String -Path "$ProjectPath/ProjectSettings/ProjectSettings.asset" -Pattern '^\s*bundleVersion:\s*(.+)$').Matches[0].Groups[1].Value.Trim()
$sha = Get-GitShortSha
if (& git -C $RepoRoot status --porcelain --untracked-files=no) { $sha = "$sha-dirty" }
# The player's build_info stamp uses this pre-build state (BuildInfoWriter): files Unity itself rewrites during the
# build must not turn a clean tree into "-dirty" (build-fix-s24).
$env:KAMION_BUILD_GIT_DIRTY = if ($sha.EndsWith('-dirty')) { '1' } else { '0' }
# "-Regions a,b" binds as an array. Spaces, NBSP and semicolons are separators too (ADR 0229 par. 2, review #129 P2-1: the
# same normalisation as build-android.ps1); -Regions given but empty is an error before Unity starts.
$regionSpec = ((((@($Regions) | Where-Object { $_ }) -join ',') -replace '[\s\u00A0;]+', ',') -replace ',{2,}', ',').Trim(',')
if ($PSBoundParameters.ContainsKey('Regions') -and -not $regionSpec) { throw "-Regions given but empty after normalisation ('$($Regions -join ',')')" }
if ($RegionsFile) {
    # Relative to the current directory first, then to the repo root; Unity gets an absolute path (it runs elsewhere).
    $rf = @($RegionsFile, (Join-Path $RepoRoot $RegionsFile)) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    if (-not $rf) { throw "-RegionsFile not found: $RegionsFile (current directory $(Get-Location), repo root $RepoRoot)" }
    $RegionsFile = (Resolve-Path -LiteralPath $rf).Path
}

# Python for the post-build step (ADR 0276): uv (doctor.ps1 checks it), else python / python3 / py -3.
function Invoke-RepoPython([string[]]$PyArgs) {
    if (Get-Command uv -ErrorAction SilentlyContinue) {
        $out = & uv run --no-project python @PyArgs
        return @{ Code = $LASTEXITCODE; Out = $out }
    }
    foreach ($c in @(@('python'), @('python3'), @('py', '-3'))) {
        if (Get-Command $c[0] -ErrorAction SilentlyContinue) {
            $pre = @($c | Select-Object -Skip 1)
            $out = & $c[0] @pre @PyArgs
            return @{ Code = $LASTEXITCODE; Out = $out }
        }
    }
    return @{ Code = 127; Out = $null }
}
$name = "kamion-$version-$sha$(if ($WorldLow) { '-low' })$(if ($regionSpec -or $RegionsFile) { '-regions' })$(if ($Development) { '-dev' })"
if ($ExperimentalKtl) { $name += '-ktl' }
$outDir = Join-Path $winDir $name
$exePath = Join-Path $outDir 'Kamion.exe'

# ---------------------------------------------------------------- build
if (-not $SkipBuild) {
    $log = Join-Path $LogsDir "build-win-$ts.log"
    $unityArgs = @('-executeMethod', 'Game.Editor.Build.BuildCommands.BuildWindowsPlayer', '-buildOutput', $exePath)
    if ($Development) { $unityArgs += '-development' }
    if ($ExperimentalKtl) { $unityArgs += '-experimentalKtl' }
    if ($WorldLow) { $unityArgs += '-worldLow' }
    if ($regionSpec) { $unityArgs += @('-regions', $regionSpec) }
    if ($RegionsFile) { $unityArgs += @('-regionsFile', $RegionsFile) }
    if ($RegionsAllowMissing) { $unityArgs += '-regionsAllowMissing' }
    if ($ExtraUnityArgs) { $unityArgs += $ExtraUnityArgs }
    $sw = [Diagnostics.Stopwatch]::StartNew()
    if ($Slot) {
        & pwsh -NoProfile -File "$PSScriptRoot/unity-slot.ps1" -Acquire -Pool unity -Owner $SlotOwner | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "Could not acquire unity slot ($LASTEXITCODE)." }
    }
    try {
        if (Test-Path -LiteralPath $outDir) { Remove-Item -LiteralPath $outDir -Recurse -Force }   # avoid merging stale *_Data
        $code = Invoke-UnityBatch -LogFile $log -Arguments $unityArgs -BuildTarget 'Win64'
    }
    finally { if ($Slot) { & pwsh -NoProfile -File "$PSScriptRoot/unity-slot.ps1" -Release -Pool unity -Owner $SlotOwner | Out-Host } }
    $result = Select-String -Path $log -Pattern 'BUILD_RESULT:.*' -ErrorAction SilentlyContinue | Select-Object -Last 1
    if ($code -ne 0 -or -not $result -or $result.Line -notmatch 'BUILD_RESULT: Succeeded' -or -not (Test-Path $exePath)) {
        Write-Host "BUILD FAILED (exit $code) after $([int]$sw.Elapsed.TotalSeconds)s, log: $log" -ForegroundColor Red
        if ($result) { Write-Host $result.Line -ForegroundColor Red }
        Show-UnityLogErrors $log
        exit ([Math]::Max(1, $code))
    }
    # Not part of the player: debug symbols of the Burst / IL2CPP step (Unity writes them next to the exe). Kept per build
    # for crash analysis (ADR 0271 proposal), outside the player folder so package-windows.py never sees them.
    $symDir = Join-Path $winDir "symbols/$name"
    foreach ($d in @(Get-ChildItem $outDir -Directory -Filter '*_DoNotShip')) {
        New-Item -ItemType Directory -Force $symDir | Out-Null
        $dst = Join-Path $symDir $d.Name
        if (Test-Path $dst) { Remove-Item $dst -Recurse -Force }
        Move-Item -LiteralPath $d.FullName -Destination $dst
    }
    # Kamion.exe is the Unity launcher stub: the same sha256 in every build (kept for completeness, not an identity).
    $hash = (Get-FileHash -Algorithm SHA256 $exePath).Hash.ToLower()
    "$hash  Kamion.exe" | Set-Content "$exePath.sha256" -Encoding ascii
    # ADR 0276: content hash of Kamion_Data -> build-id.json (read by the player) + launchers: Kamion-okno.cmd (window),
    # Kamion-d3d12.cmd (-force-d3d12, D3D11 default: ADR 0291), Kamion-<region>.cmd per region, Kamion-korytarz(-d3d12).cmd only with the knyszyn-s tile scene
    # (postbuild prints a WARNING on stderr when the corridor is left out).
    $postArgs = @("$RepoRoot/scripts/postbuild-windows.py", $outDir, '--log', $log, '--git-sha', $sha)
    if ($ExperimentalKtl) { $postArgs += '--experimental-ktl' }
    $post = Invoke-RepoPython $postArgs
    $pbLine = @($post.Out) | Where-Object { "$_" -match '^\{' } | Select-Object -Last 1
    if ($post.Code -ne 0 -or -not $pbLine) {
        Write-Host "POSTBUILD FAILED (exit $($post.Code)): scripts/postbuild-windows.py - the player is built but has no content hash / launchers" -ForegroundColor Red
        exit 5
    }
    $pb = $pbLine | ConvertFrom-Json
    $files = @(Get-ChildItem $outDir -Recurse -File)
    $bytes = ($files | Measure-Object Length -Sum).Sum
    [ordered]@{
        name = $name; version = $version; sha = $sha; exe = $exePath; exeSha256 = $hash
        contentHash = $pb.contentHash; contentSha256 = $pb.contentSha256; contentFiles = $pb.contentFiles; contentBytes = $pb.contentBytes
        files = $files.Count; totalBytes = $bytes; totalMB = [Math]::Round($bytes / 1MB, 1)
        regions = $regionSpec; regionsFile = $RegionsFile; regionIds = @($pb.regionIds); launchers = @($pb.launchers)
        worldHigh = (-not $WorldLow); development = [bool]$Development; experimentalKtl = [bool]$ExperimentalKtl
        buildSeconds = [int]$sw.Elapsed.TotalSeconds; log = $log; result = $result.Line
    } | ConvertTo-Json | Set-Content (Join-Path $outDir 'build.json') -Encoding utf8
    Write-Host $result.Line
    Write-Host ("EXE    {0} (folder {1:N1} MB, {2} files) in {3}s" -f $exePath, ($bytes / 1MB), $files.Count, [int]$sw.Elapsed.TotalSeconds)
    Write-Host "CONTENT $($pb.contentHash) (Kamion_Data, $($pb.contentFiles) files; Kamion.exe sha256 $hash is the Unity stub, same in every build)"
    Write-Host "RUN    $(@($pb.launchers) -join ', ')"
    if (@($pb.skippedRegionIds).Count) { Write-Warning "no launcher for region id(s): $(@($pb.skippedRegionIds) -join ', ')" }
    Write-Host "log    $log"
} elseif ($exeArg) {
    if (-not (Test-Path $exeArg)) { throw "-Exe not found: $exeArg" }
    $exePath = (Resolve-Path $exeArg).Path
}

if ($Package) {
    if (-not (Test-Path $exePath)) { throw "-Package: no player at $exePath" }
    $pkg = Invoke-RepoPython (@("$RepoRoot/scripts/package-windows.py", (Split-Path $exePath -Parent)) + $PackageArgs)
    @($pkg.Out) | ForEach-Object { Write-Host $_ }
    if ($pkg.Code -ne 0) { Write-Host "PACKAGE FAILED (exit $($pkg.Code))" -ForegroundColor Red; exit 6 }
}

if (-not $Run) { exit 0 }

# ---------------------------------------------------------------- run (windowed, timed, screenshot)
if (-not (Test-Path $exePath)) { throw "no player at $exePath (build first or pass -Exe)" }
$runId = "$ts-$([guid]::NewGuid().ToString('N'))"
$runDir = (New-Item -ItemType Directory -Path (Join-Path $winDir "runs/$runId")).FullName
$playerLog = Join-Path (Resolve-Path -LiteralPath $LogsDir).Path "win-run-$runId.log"
$shot = Join-Path $runDir 'shot.png'
$diagDir = Join-Path $runDir 'diag'
$fs = if ($WindowMode -eq 'borderless') { '1' } else { '0' }
$playerArgs = @('-screen-fullscreen', $fs, '-screen-width', "$Width", '-screen-height', "$Height", '-logFile', $playerLog,
    '-shot', $shot, '-shot_t', "$ShotSeconds", '-quit_t', "$RunSeconds")
if ($WindowMode -eq 'borderless') { $playerArgs += @('-window-mode', 'borderless') }
if ($Tier) { $playerArgs += @('-tier', $Tier) }
if ($Fps -gt 0) { $playerArgs += @('-fps', "$Fps") }
if ($Scene) { $playerArgs += @('-scene', $Scene) }
if ($Autopilot) { $playerArgs += @('-autopilot', $Autopilot) }
if ($Speed) { $playerArgs += @('-speed', $Speed) }
if ($ExtraPlayerArgs) { $playerArgs += $ExtraPlayerArgs }
Write-Host "run: $exePath $($playerArgs -join ' ')"
$startInfo = [Diagnostics.ProcessStartInfo]::new($exePath)
foreach ($arg in $playerArgs) { $startInfo.ArgumentList.Add($arg) }
# Set only for this process. Other player launches keep their own diagnostics location.
$startInfo.Environment['KAMION_RUN_DIAGNOSTICS_DIR'] = $diagDir
$p = [Diagnostics.Process]::Start($startInfo)
$null = $p.Handle
$probe = $null
if (-not $NoSysload) {
    # ADR 0333: background probe (BelowNormal, ~21 ms CPU/s) -> <runDir>/sysload.csv; analysed by tools/pcperf/pacing_attribution.py.
    $probeScript = Join-Path $PSScriptRoot 'sysload-sampler.ps1'
    $probe = Start-Process pwsh -ArgumentList @('-NoProfile', '-File', ('"{0}"' -f $probeScript),
        '-GamePid', "$($p.Id)", '-OutDir', ('"{0}"' -f $runDir)) -PassThru -WindowStyle Hidden
}
if (-not $p.WaitForExit(($RunSeconds + 120) * 1000)) {
    Write-Host "player did not quit within $($RunSeconds + 120) s - killed" -ForegroundColor Red
    $p.Kill(); $p.WaitForExit(); $hung = $true
}
Copy-Item $playerLog (Join-Path $runDir 'player.log') -ErrorAction SilentlyContinue
if ($probe) { $null = $probe.WaitForExit(15000) }
$diagFiles = 'summary.json', 'frametimes.csv'
$confirmation = "[DIAG] run output pid=$($p.Id) dir=$diagDir"
$diagnosticsAttached = $false
if (-not (Select-String -LiteralPath $playerLog -Pattern ('^' + [regex]::Escape($confirmation) + '$') -CaseSensitive -Quiet -ErrorAction SilentlyContinue)) {
    $diagReason = 'player log did not confirm the diagnostics directory and PID for this run'
} else {
    $missing = foreach ($file in $diagFiles) {
        $item = Get-Item -LiteralPath (Join-Path $diagDir $file) -ErrorAction SilentlyContinue
        if ($item -isnot [IO.FileInfo] -or $item.Length -eq 0) { $file }
    }
    if ($missing) {
        $diagReason = "missing or empty from this run: $($missing -join ', ')"
    } else {
        try {
            foreach ($file in $diagFiles) {
                Move-Item -LiteralPath (Join-Path $diagDir $file) -Destination (Join-Path $runDir $file)
            }
            $diagnosticsAttached = $true
        } catch {
            foreach ($file in $diagFiles) {
                Remove-Item -LiteralPath (Join-Path $runDir $file) -ErrorAction SilentlyContinue
            }
            $diagReason = "could not attach the pair: $($_.Exception.Message)"
        }
    }
}
if (-not $diagnosticsAttached) {
    $message = "[DIAG] skipped diagnostics and pacing: $diagReason"
    Write-Warning $message
    Set-Content -LiteralPath (Join-Path $runDir 'diagnostics.log') -Value $message
}
Select-String -Path $playerLog -Pattern '^\[BOOT\] Kamion|\[START\] region|\[LAB\] DrivingLab ready|\[AUTOSHOT\] screenshot' -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "  $($_.Line.Trim())" }
if ($probe -and $diagnosticsAttached -and (Test-Path -LiteralPath (Join-Path $runDir 'sysload.csv') -PathType Leaf)) {
    $pa = Invoke-RepoPython @("$RepoRoot/tools/pcperf/pacing_attribution.py", $runDir, '--json', (Join-Path $runDir 'pacing.json'))
    @($pa.Out) | Select-Object -First 4 | ForEach-Object { Write-Host "  [PACING] $_" }
}
Select-String -Path $playerLog -Pattern '^\[DIAG\] t=' -ErrorAction SilentlyContinue | Select-Object -Last 3 | ForEach-Object { Write-Host "  $($_.Line.Trim())" }
$bad = Select-String -Path $playerLog -Pattern 'Exception|Crash!!!|NullReference|Shader error|ArgumentException' -ErrorAction SilentlyContinue
$exit = if ($hung) { -1 } else { $p.ExitCode }
if ($hung -or $exit -ne 0 -or $bad -or -not (Test-Path $shot)) {
    Write-Host "  PROBLEMS (exit=$exit, suspicious lines=$(@($bad).Count), screenshot=$(Test-Path $shot)) - see $playerLog" -ForegroundColor Red
    $bad | Select-Object -First 15 | ForEach-Object { Write-Host "    $($_.Line.Trim())" -ForegroundColor Red }
    exit 4
}
Write-Host "  OK: player quit with 0, no exceptions; screenshot $shot; log $playerLog; run dir $runDir"
exit 0
