# Shared by the recorder and batch measurement resume validation.
function Get-PcMetricsLaunchArguments {
    param(
        [string]$OutDir, [string]$Scene, [string]$Tier, [int]$Fps,
        [int]$Width = 1920, [int]$Height = 1080, [string]$WindowMode = 'borderless',
        [int]$DurationSeconds = 90, [int]$WarmupSeconds = 5, [int]$StartupTimeoutSeconds = 300,
        [string]$Label, [string]$Class, [string]$Start, [int]$VSync = -1, [string[]]$Extra = @()
    )
    $fullscreen = if ($WindowMode -eq 'windowed') { '0' } else { '1' }
    $launchArgs = @(
        '-metrics', $OutDir,
        '-metricsSeconds', "$DurationSeconds",
        '-metricsWarmup', "$WarmupSeconds",
        '-metricsTimeout', "$StartupTimeoutSeconds",
        '-logFile', (Join-Path $OutDir 'Player.log'),
        '-screen-width', "$Width", '-screen-height', "$Height",
        '-screen-fullscreen', $fullscreen
    )
    if ($WindowMode -ne 'windowed') { $launchArgs += @('-window-mode', $WindowMode) }
    if ($Label) { $launchArgs += @('-metricsLabel', $Label) } elseif ($Class) { $launchArgs += @('-metricsLabel', $Class) }
    if ($Start) { $launchArgs += @('-metricsStart', $Start) }
    if ($VSync -ge 0) { $launchArgs += @('-metricsVsync', "$VSync") }
    if ($Tier) { $launchArgs += @('-tier', $Tier) }
    if ($Fps -gt 0) { $launchArgs += @('-fps', "$Fps") }
    if ($Scene) { $launchArgs += @('-scene', $Scene) }
    foreach ($kv in ($Extra -split ',' | Where-Object { $_ })) {
        $k, $v = $kv -split '=', 2
        if ($k -in 'metrics', 'logFile') { throw "-Extra cannot set -$k; use -OutDir for measurement output." }
        $launchArgs += @("-$k", $v)
    }
    return $launchArgs
}

function Get-PcMetricsBuildIdentity([string]$ExePath) {
    $buildDir = Split-Path $ExePath -Parent
    $verified = $null
    # Builds before ADR 0276 can still be measured without a content identity.
    if (Test-Path -LiteralPath (Join-Path $buildDir 'build-id.json')) {
        $postbuild = Join-Path $PSScriptRoot 'postbuild-windows.py'
        $result = & uv run --no-project python $postbuild --check -- $buildDir
        if ($LASTEXITCODE -ne 0) {
            throw "Cannot verify Kamion_Data against build-id.json in '$buildDir'. Use the original player folder or rebuild."
        }
        $verified = $result | ConvertFrom-Json
    }
    [ordered]@{
        exeSha256 = (Get-FileHash -LiteralPath $ExePath -Algorithm SHA256).Hash.ToLowerInvariant()
        buildGitSha = $verified.gitSha
        contentHash = $verified.contentHash
    }
}

function Test-PcMetricsReportInputs {
    param([string]$RunDir, $Report)

    $hashes = $Report.inputs_sha256
    if ($hashes -isnot [System.Collections.IDictionary]) {
        Write-Verbose 'Saved PC report has no input hashes.'
        return $false
    }
    $required = 'run.json', 'frames.csv', 'memory.csv', 'pc-metrics-meta.json'
    foreach ($name in $required + @('process.csv', 'Player.log')) {
        $path = Join-Path $RunDir $name
        $expected = $hashes[$name]
        if ($hashes.Contains($name) -and $null -eq $expected -and $name -notin $required -and
            -not (Test-Path -LiteralPath $path -ErrorAction Stop)) { continue }
        if ($expected -isnot [string] -or $expected -cnotmatch '^[a-f0-9]{64}$' -or
            -not (Test-Path -LiteralPath $path -PathType Leaf -ErrorAction Stop) -or
            ($name -in $required -and (Get-Item -LiteralPath $path -ErrorAction Stop).Length -eq 0) -or
            (Get-FileHash -LiteralPath $path -Algorithm SHA256 -ErrorAction Stop).Hash.ToLowerInvariant() -cne $expected) {
            Write-Verbose "Saved PC report input missing or changed: $name"
            return $false
        }
    }
    return $true
}

function Test-PcMetricsCompletedRun {
    param([string]$RunDir, $Build, [string[]]$Arguments, [string]$Class)

    if (-not (Test-Path -LiteralPath (Join-Path $RunDir 'pc-report.json') -PathType Leaf)) { return $false }
    try {
        $report = Get-Content -LiteralPath (Join-Path $RunDir 'pc-report.json') -Raw -ErrorAction Stop | ConvertFrom-Json -AsHashtable
        $meta = Get-Content -LiteralPath (Join-Path $RunDir 'pc-metrics-meta.json') -Raw -ErrorAction Stop | ConvertFrom-Json -AsHashtable
        if ($report.format -cne 'kamion/pc-report/1' -or
            $report.verdict -cnotin 'PASS', 'FAIL', 'NO_BUDGET' -or $report.invalid_reasons -or
            $report.player_process.exit_code -ne 0 -or $report.player_process.timed_out -isnot [bool] -or $report.player_process.timed_out -or
            $meta.playerExitCode -ne 0 -or $meta.playerTimedOut -isnot [bool] -or $meta.playerTimedOut) { return $false }
        return ($Build.exeSha256 -ceq $meta.exeSha256 -and
            $Build.buildGitSha -ceq $meta.buildGitSha -and $Build.contentHash -ceq $meta.contentHash -and
            $Class -ceq [string]$meta.class -and $Class -ceq [string]$report.class.name -and
            $meta.arguments -is [array] -and
            (ConvertTo-Json -InputObject $Arguments -Compress) -ceq (ConvertTo-Json -InputObject $meta.arguments -Compress) -and
            (Test-PcMetricsReportInputs -RunDir $RunDir -Report $report))
    } catch {
        return $false
    }
}
