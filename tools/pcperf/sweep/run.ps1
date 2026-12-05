<#
  pc-budget-s23 (D83): sweep frame time vs tris/draws per tier on the RTX 5070 dev machine ("emulacja" klas D74, D76).
  Runs scripts/pc-metrics.ps1 for each point x config. Output: artifacts/pc-budget-s23/runs/<point>__<cfg>/
  Resumable: reassess validated measurements matching the current build and launch arguments.
  Do NOT start while Unity.exe / build_world.py run (watch.ps1 guards this; run.ps1 re-checks before every run and pauses).
#>
param(
    [string]$Exe = 'C:\Users\matma\Documents\Claude\kamion\artifacts\win\kamion-0.1.0-e28533ca31-regions\Kamion.exe',
    [int]$DurationSeconds = 40,
    [switch]$DryRun,
    [string]$OutDir = 'C:\Users\matma\Documents\Claude\kamion\artifacts\pc-budget-s23'
)
$ErrorActionPreference = 'Continue'
$Main = 'C:\Users\matma\Documents\Claude\kamion'
$Root = [IO.Path]::TrimEndingDirectorySeparator($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir))
$Runs = Join-Path $Root 'runs'
$Status = Join-Path $Root 'run.status'
$Live = Join-Path $Main 'artifacts\live\pc-budget-s23.md'
$Scripts = Join-Path $PSScriptRoot '../../../scripts'
if (-not (Test-Path -LiteralPath (Join-Path $Scripts 'pc-metrics-run.ps1'))) {
    # Historical D83 launchers were copied into the series artifact directory.
    $Scripts = Join-Path $Main 'scripts'
}
$Scripts = (Resolve-Path -LiteralPath $Scripts -ErrorAction Stop).Path
. "$Scripts/pc-metrics-run.ps1"
$Parser = Join-Path (Split-Path $Scripts -Parent) 'tools/pcperf/pc_metrics.py'
$identity = $null
if (-not $DryRun -or (Test-Path -LiteralPath $Exe -PathType Leaf)) {
    $Exe = (Resolve-Path -LiteralPath $Exe -ErrorAction Stop).Path
    $identity = Get-PcMetricsBuildIdentity $Exe
}
if (-not $DryRun) { New-Item -ItemType Directory -Force $Runs -ErrorAction Stop | Out-Null }

# Points: region scene + route_s (truck spawned standing on the start route, chase camera = default view).
# Spread: dense city (C, Dojlidy, Maczka, Kleeberga, Knyszynska) -> town (Knyszyn, Tykocin, Monki) -> open road (dk65, knyszyn-w).
$Points = @(
    @{ id = 'c-300';          scene = 'bialystok-industrial-c'; s = 300 },
    @{ id = 'c-1500';         scene = 'bialystok-industrial-c'; s = 1500 },
    @{ id = 'dojlidy-400';    scene = 'bialystok-dojlidy';      s = 400 },
    @{ id = 'maczka-400';     scene = 'bialystok-maczka';       s = 400 },
    @{ id = 'kleeberga-400';  scene = 'bialystok-kleeberga';    s = 400 },
    @{ id = 'knyszynska-400'; scene = 'bialystok-knyszynska';   s = 400 },
    @{ id = 'knyszyn-300';    scene = 'knyszyn';                s = 300 },
    @{ id = 'tykocin-300';    scene = 'dw671-tykocin-01';       s = 300 },
    @{ id = 'monki-300';      scene = 'dk65-monki-01';          s = 300 },
    @{ id = 'dk65-03-500';    scene = 'dk65-03';                s = 500 },
    @{ id = 'knyszyn-w-500';  scene = 'knyszyn-w';              s = 500 }
)
# Configs: D74 class emulation (min = Low 1080p30, zalecany = High 1080p60) + uncapped per tier for the cost curve.
$Configs = @(
    @{ id = 'min-Low-30';       tier = 'Low';    fps = 30;   vsync = -1; cls = 'min' },
    @{ id = 'zal-High-60';      tier = 'High';   fps = 60;   vsync = -1; cls = 'zalecany' },
    @{ id = 'unc-Low';          tier = 'Low';    fps = 1000; vsync = 0;  cls = '' },
    @{ id = 'unc-Medium';       tier = 'Medium'; fps = 1000; vsync = 0;  cls = '' },
    @{ id = 'unc-High';         tier = 'High';   fps = 1000; vsync = 0;  cls = '' },
    @{ id = 'unc-Ultra';        tier = 'Ultra';  fps = 1000; vsync = 0;  cls = '' }
)

function Test-Busy {
    $procs = Get-CimInstance Win32_Process -ErrorAction SilentlyContinue
    $u = @($procs | Where-Object { $_.Name -ieq 'Unity.exe' })
    $b = @($procs | Where-Object { $_.CommandLine -match 'build_world\.py' })
    if ($u.Count -or $b.Count) { return "Unity.exe=$($u.Count) build_world=$($b.Count)" }
    return ''
}
function Write-Status([string]$msg) {
    if ($DryRun) { return }
    $line = "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $msg"
    Add-Content -Path $Status -Value $line
    if ($Root -eq (Join-Path $Main 'artifacts\pc-budget-s23')) { Add-Content -Path $Live -Value "- $line" }
}

function Update-PcMetricsAssessment([string]$RunDir, [string]$Class) {
    $ErrorActionPreference = 'Stop'
    $original = Join-Path $RunDir 'pc-report.json'
    $current = Join-Path $RunDir 'pc-report-current'
    $saved = if (Test-Path -LiteralPath "$current.json") { "$current.json" } else { $original }
    $stagingDir = if ($DryRun) { [IO.Path]::GetTempPath() } else { $RunDir }
    $output = Join-Path $stagingDir "d83-$([guid]::NewGuid().ToString('N'))"
    try {
        $parserArgs = @('run', '--no-project', 'python', $Parser, $RunDir, '--allow-context-mismatch', '--out', $output)
        if ($Class) { $parserArgs += @('--class', $Class) }
        # A nonzero parser exit may still produce a report (FAIL or INVALID).
        $PSNativeCommandUseErrorActionPreference = $false
        & uv @parserArgs | Out-Null
        $code = $LASTEXITCODE
        if ($code -notin 0, 1, 2 -or -not (Test-Path -LiteralPath "$output.json" -PathType Leaf) -or
            -not (Test-Path -LiteralPath "$output.md" -PathType Leaf)) {
            throw "Cannot reassess '$RunDir' with '$Parser' (exit $code)."
        }
        $originalAssessment = [System.Text.Json.Nodes.JsonNode]::Parse([IO.File]::ReadAllText($original))
        $assessment = [System.Text.Json.Nodes.JsonNode]::Parse([IO.File]::ReadAllText("$output.json"))
        if (-not [System.Text.Json.Nodes.JsonNode]::DeepEquals($originalAssessment['inputs_sha256'], $assessment['inputs_sha256'])) {
            throw "Inputs changed while reassessing '$RunDir'."
        }
        $savedAssessment = $originalAssessment
        if ($saved -ne $original) {
            $savedAssessment = [System.Text.Json.Nodes.JsonNode]::Parse([IO.File]::ReadAllText($saved))
        }
        $changed = -not [System.Text.Json.Nodes.JsonNode]::DeepEquals($savedAssessment, $assessment)
        if ($changed -and -not $DryRun) {
            [IO.File]::Move("$output.md", "$current.md", $true)
            [IO.File]::Move("$output.json", "$current.json", $true)
        }
        return $changed
    } finally {
        [IO.File]::Delete("$output.json")
        [IO.File]::Delete("$output.md")
    }
}

$total = $Points.Count * $Configs.Count; $n = 0
Write-Status "run.ps1 start: $total runs x ${DurationSeconds}s"
foreach ($c in $Configs) {          # config-major: every tier gets all points even if the sweep is cut short
    foreach ($p in $Points) {
        $n++
        $dir = Join-Path $Runs "$($p.id)__$($c.id)"
        $label = "pcbudget-$($p.id)-$($c.id)"
        $extra = "route_s=$($p.s),metricsMaxFps=1000"
        $expected = @(Get-PcMetricsLaunchArguments -OutDir $dir -Scene $p.scene -Tier $c.tier -Fps $c.fps `
            -DurationSeconds $DurationSeconds -WarmupSeconds 8 -VSync $c.vsync -Label $label -Extra $extra)
        if ($identity -and (Test-PcMetricsCompletedRun -RunDir $dir -Build $identity -Arguments $expected -Class $c.cls)) {
            $changed = Update-PcMetricsAssessment -RunDir $dir -Class $c.cls
            if ($DryRun) {
                $action = if ($changed) { 'reassess' } else { 'reuse' }
                Write-Host "$action $($p.id) $($c.id)"
            } elseif ($changed) {
                Write-Status "$n/$total $($p.id) $($c.id) reassessed: pc-report-current.json"
            }
            continue
        }
        # pause while the machine is busy (max 2 h per pause), never measure under load
        $waited = 0
        if ($DryRun) {
            $action = if (Test-Path -LiteralPath $dir) { 'archive and retry' } else { 'measure' }
            Write-Host "$action $($p.id) $($c.id)"
            continue
        }
        while (($busy = Test-Busy) -and $waited -lt 7200) {
            if ($waited % 600 -eq 0) { Write-Status "pause ($busy) before $n/$total" }
            Start-Sleep 60; $waited += 60
        }
        if ($busy) { Write-Status "ABORT: machine busy > 2 h ($busy)"; exit 3 }
        if (Get-Process -Name Kamion -ErrorAction SilentlyContinue) { Write-Status "skip: Kamion already running"; Start-Sleep 30; continue }
        $attemptId = [guid]::NewGuid().ToString('N')
        if (Test-Path -LiteralPath $dir) {
            $archiveDir = Join-Path $Root 'previous-attempts'
            New-Item -ItemType Directory -Force $archiveDir -ErrorAction Stop | Out-Null
            Move-Item -LiteralPath $dir -Destination (Join-Path $archiveDir "$($p.id)__$($c.id)-$attemptId") -ErrorAction Stop
        }
        $a = @('-NoProfile', '-File', (Join-Path $Scripts 'pc-metrics.ps1'),
            '-Exe', $Exe, '-Scene', $p.scene, '-Tier', $c.tier, '-Fps', $c.fps, '-Width', 1920, '-Height', 1080,
            '-DurationSeconds', $DurationSeconds, '-WarmupSeconds', 8, '-OutDir', $dir,
            '-Label', $label, '-Extra', $extra, '-AllowContextMismatch')
        if ($c.vsync -ge 0) { $a += @('-VSync', $c.vsync) }
        if ($c.cls) { $a += @('-Class', $c.cls) }
        & pwsh @a *> (Join-Path $Root "$($p.id)__$($c.id)-$attemptId.stdout.txt")
        Write-Status "$n/$total $($p.id) $($c.id) exit=$LASTEXITCODE"
        Start-Sleep 5
    }
}
Write-Status 'run.ps1 DONE'
