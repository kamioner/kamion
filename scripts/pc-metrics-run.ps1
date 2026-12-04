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
