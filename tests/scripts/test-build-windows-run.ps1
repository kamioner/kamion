param([Parameter(Mandatory)][string]$Out)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/../..").Path
$root = (New-Item -ItemType Directory -Path $Out).FullName
$wrapper = Join-Path $root 'build-windows.ps1'
$source = Get-Content -Raw -LiteralPath "$repo/scripts/build-windows.ps1"
$launch = '[Diagnostics.Process]::Start($startInfo)'
if (-not $source.Contains($launch)) { throw 'Player launch seam changed.' }
# Replace only the OS call. The wrapper still constructs the real process arguments and environment.
$source.Replace($launch, '(Start-FixturePlayer $startInfo)') | Set-Content -LiteralPath $wrapper
@'
$RepoRoot = $repo
$ProjectPath = $fixture
$ArtifactsDir = Join-Path $fixture 'run artifacts'
$LogsDir = Join-Path $ArtifactsDir 'logs'
function Get-Timestamp { 'same-timestamp' }
function Get-GitShortSha { 'offline' }
'@ | Set-Content -LiteralPath "$root/env.ps1"
$fixture = (New-Item -ItemType Directory -Path "$root/fixture").FullName
New-Item -ItemType Directory -Path "$fixture/ProjectSettings" | Out-Null
Set-Content -LiteralPath "$fixture/ProjectSettings/ProjectSettings.asset" '  bundleVersion: 0.1.0'
$exe = Join-Path $fixture 'fake player.exe'
Set-Content -LiteralPath $exe 'synthetic player'

function Write-FixturePair($directory, $frame, $files = @('summary.json', 'frametimes.csv')) {
    New-Item -ItemType Directory -Force -Path $directory | Out-Null
    if ('summary.json' -in $files) {
        @{ frameMs = $frame } | ConvertTo-Json | Set-Content -LiteralPath "$directory/summary.json"
    }
    if ('frametimes.csv' -in $files) {
        Set-Content -LiteralPath "$directory/frametimes.csv" -Value 'frame,t_s,frame_ms', "1,11,$frame"
    }
}

function Start-FixturePlayer([Diagnostics.ProcessStartInfo]$info) {
    $argsList = $info.ArgumentList
    $log = $argsList[$argsList.IndexOf('-logFile') + 1]
    $shot = $argsList[$argsList.IndexOf('-shot') + 1]
    $diag = $info.Environment['KAMION_RUN_DIAGNOSTICS_DIR']
    if ($info.FileName -ne $exe -or $diag -ne (Join-Path (Split-Path -Parent $shot) 'diag') -or
        $argsList[$argsList.IndexOf('-fixture-arg') + 1] -ne 'argument with spaces' -or
        $env:KAMION_RUN_DIAGNOSTICS_DIR -eq $diag -or (Test-Path -LiteralPath $diag)) {
        throw 'Incorrect player invocation or reused diagnostics directory.'
    }

    $playerPid = 517
    $boot = "[BOOT] Kamion synthetic $caseName"
    $confirmation = "[DIAG] run output pid=$playerPid dir=$diag"
    switch ($caseName) {
        'legacy' { $confirmation = "[BOOT] diagnostics output: $localLow" }
        'unconfirmed' { $confirmation = $null }
        'foreign-pid' { $confirmation = "[DIAG] run output pid=518 dir=$diag" }
        'parallel' {
            # A different invocation with the same timestamp writes while the current one is active.
            $other = Join-Path (Split-Path -Parent (Split-Path -Parent $diag)) 'same-timestamp-other/diag'
            Write-FixturePair $other 91
            $confirmation = "[DIAG] run output pid=$playerPid dir=$other"
        }
        'exception' { $boot += ' NullReferenceException' }
    }
    Set-Content -LiteralPath $log -Value @($boot; if ($confirmation) { $confirmation })
    if ($caseName -ne 'no-shot') { Set-Content -LiteralPath $shot "synthetic shot $caseName" }
    switch ($caseName) {
        'legacy' { Write-FixturePair $localLow 16 }
        'stale-only' {}
        'parallel' {}
        'summary-only' { Write-FixturePair $diag 16 @('summary.json') }
        'frames-only' { Write-FixturePair $diag 16 @('frametimes.csv') }
        'empty-frames' {
            Write-FixturePair $diag 16 @('summary.json')
            New-Item -ItemType File -Path "$diag/frametimes.csv" | Out-Null
        }
        default { Write-FixturePair $diag 16 }
    }
    if ($caseName -eq 'newer-foreign') {
        $foreign = Join-Path $env:USERPROFILE 'AppData/LocalLow/Test/Foreign/diag'
        Write-FixturePair $foreign 91
        (Get-Item -LiteralPath "$foreign/summary.json").LastWriteTimeUtc = [DateTime]::UtcNow.AddSeconds(1)
    }

    $process = [pscustomobject]@{
        Handle = 0
        Id = $playerPid
        ExitCode = if ($caseName -eq 'nonzero') { 7 } else { 0 }
        Hung = $caseName -eq 'hung'
    }
    $process | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value { -not $this.Hung }
    $process | Add-Member -MemberType ScriptMethod -Name Kill -Value { $this.Hung = $false }
    $process
}

function Start-Process($FilePath, $ArgumentList, [switch]$PassThru, $WindowStyle) {
    if ($FilePath -ne 'pwsh' -or -not $PassThru -or $WindowStyle -ne 'Hidden' -or
        $ArgumentList[$ArgumentList.IndexOf('-GamePid') + 1] -ne '517') {
        throw 'Incorrect system load probe invocation.'
    }
    $run = $ArgumentList[$ArgumentList.IndexOf('-OutDir') + 1].Trim('"')
    Set-Content -LiteralPath "$run/sysload.csv" 't_game_s,cpu_other_pct,game_fg', '12,0,1'
    $process = [pscustomobject]@{ Id = 518 }
    $process | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value { $true }
    $process
}

$previousProfile = $env:USERPROFILE
$previousDirty = $env:KAMION_BUILD_GIT_DIRTY
try {
    $runs = Join-Path $fixture 'run artifacts/win/runs'
    $results = foreach ($noSysload in $false, $true) {
        foreach ($caseName in 'control', 'stale-only', 'newer-foreign', 'summary-only', 'frames-only', 'empty-frames',
            'parallel', 'foreign-pid', 'unconfirmed', 'legacy', 'no-shot', 'exception', 'nonzero', 'hung') {
            $env:USERPROFILE = Join-Path $fixture "profile-$caseName"
            $localLow = Join-Path $env:USERPROFILE 'AppData/LocalLow/Test/Kamion/diag'
            Write-FixturePair $localLow 57
            Get-ChildItem -LiteralPath $localLow -File | ForEach-Object { $_.LastWriteTimeUtc = [DateTime]::UtcNow.AddSeconds(-120) }
            $before = @(Get-ChildItem -LiteralPath $runs -Directory -ErrorAction SilentlyContinue).FullName
            $invocation = @{
                SkipBuild = $true; Run = $true; Exe = $exe; RunSeconds = 15; ShotSeconds = 0; NoSysload = $noSysload
                ExtraPlayerArgs = @('-fixture-arg', 'argument with spaces')
            }
            $output = & $wrapper @invocation *>&1
            $code = $LASTEXITCODE
            $run = @(Get-ChildItem -LiteralPath $runs -Directory | Where-Object {
                $_.FullName -notin $before -and $_.Name -match '^same-timestamp-[0-9a-f]{32}$'
            })
            if ($run.Count -ne 1) { throw "Expected one new run for $caseName, got $($run.Count): $output" }
            $run = $run[0].FullName
            $output | Set-Content -LiteralPath "$run/wrapper.log"
            $wantPair = $caseName -in 'control', 'newer-foreign', 'no-shot', 'exception', 'nonzero', 'hung'
            $wantPacing = $wantPair -and -not $noSysload
            $wantCode = if ($caseName -in 'no-shot', 'exception', 'nonzero', 'hung') { 4 } else { 0 }
            $summary = Test-Path -LiteralPath "$run/summary.json"
            $frames = Test-Path -LiteralPath "$run/frametimes.csv"
            $pacing = Test-Path -LiteralPath "$run/pacing.json"
            $sample = if ($frames) { [int](Import-Csv -LiteralPath "$run/frametimes.csv").frame_ms }
            $diagnostic = if (Test-Path -LiteralPath "$run/diagnostics.log") { Get-Content -LiteralPath "$run/diagnostics.log" }
            $wantReason = switch ($caseName) {
                'stale-only' { 'missing or empty from this run: summary.json, frametimes.csv' }
                'summary-only' { 'missing or empty from this run: frametimes.csv' }
                'frames-only' { 'missing or empty from this run: summary.json' }
                'empty-frames' { 'missing or empty from this run: frametimes.csv' }
                { $_ -in 'parallel', 'foreign-pid', 'unconfirmed', 'legacy' } { 'did not confirm the diagnostics directory and PID' }
            }
            if ($code -ne $wantCode -or $summary -ne $wantPair -or $frames -ne $wantPair -or $pacing -ne $wantPacing -or
                (Test-Path -LiteralPath "$run/sysload.csv") -eq $noSysload -or
                -not (Select-String -LiteralPath "$run/player.log" -SimpleMatch "[BOOT] Kamion synthetic $caseName" -Quiet) -or
                (Test-Path -LiteralPath "$run/shot.png") -ne ($caseName -ne 'no-shot') -or
                ($wantPair -and ($sample -ne 16 -or (Get-Content -LiteralPath "$run/summary.json" -Raw | ConvertFrom-Json).frameMs -ne 16)) -or
                ($pacing -and (Get-Content -LiteralPath "$run/pacing.json" -Raw | ConvertFrom-Json).frames -ne 1) -or
                ($wantReason -and ($diagnostic -notlike "*$wantReason*" -or "$output" -notlike "*$wantReason*")) -or
                ($wantPair -and $diagnostic)) {
                throw "Unexpected result for $caseName (NoSysload=$noSysload). See $run/wrapper.log. $output"
            }
            [pscustomobject]@{ Case = $caseName; NoSysload = $noSysload; Code = $code; FrameMs = $sample; Pacing = $pacing; Reason = $diagnostic }
        }
    }
    $results | ConvertTo-Json | Set-Content -LiteralPath "$root/results.json"
    $results | Format-Table Case, NoSysload, Code, FrameMs, Pacing -AutoSize
} finally {
    $env:USERPROFILE = $previousProfile
    $env:KAMION_BUILD_GIT_DIRTY = $previousDirty
}
