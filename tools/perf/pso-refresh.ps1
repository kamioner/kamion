<#
.SYNOPSIS
  ADR 0177: refresh the A16 Low PSO collections (ADR 0113) after a world regeneration, with a before/after p99 check. ONE command.
.DESCRIPTION
  Run from the repo (main) AFTER the regeneration and the clean release APK of that state (-BeforeApk). Steps:
    1. Development APK (Unity slot; build-android.ps1 -Tier Low -Development), then `git checkout` of the files the build touches.
    2. A16 trace: G3-A `pso_trace 90 pso_tag g3a`, G3-B `pso_trace 95 pso_tag g3b` (tracing works only in Development, ADR 0113),
       adb pull of pso_Vulkan_Low_g3{a,b}.graphicsstate; refuses files < 4 KB (0 states = release trace / failed trace).
    3. Copy into game/Assets/_Project/Rendering/Resources/Pso/ (existing .meta kept -> same GUIDs).
    4. Release APK with the new collections (Unity slot).
    5. A16 before/after x2, interleaved (before A,B / after A,B / before A,B / after A,B), then tools/perf/p99_spikes.py --summary.
  Phone runs use tools/perf/phone-p99.ps1 (PHONE_RUN lock, adb retry, keyguard reject). The A16 must be unlocked.
  Finish active Unity jobs before starting the phone steps. The PHONE_RUN lock is held only during those steps.
  Outputs: artifacts/perf-p99-0177/refresh-<ts>/ (logs, pulled collections, runs, summary.txt).
  Commit afterwards: the two .graphicsstate files (and nothing from ProjectSettings).
.EXAMPLE
  pwsh tools/perf/pso-refresh.ps1 -BeforeApk artifacts/apk/kamion-0.1.0-<sha>.apk
  pwsh tools/perf/pso-refresh.ps1 -BeforeApk ... -SkipDevBuild -DevApk artifacts/apk/kamion-0.1.0-<sha>-dev.apk   # reuse a dev APK
#>
param(
    [Parameter(Mandatory = $true)] [string]$BeforeApk,
    [string]$DevApk = '',
    [switch]$SkipDevBuild,
    [string]$AfterApk = '',
    [switch]$SkipAfterBuild,
    [int]$Repeats = 2,
    [string]$TraceFrom = '',   # reuse trace/ from an earlier refresh-<ts> dir (skips dev build + phone trace)
    [string]$Owner = 'pso-refresh'
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot)
Set-Location $repo
. (Join-Path $repo 'scripts/env.ps1')
$ts = Get-Date -Format 'yyyyMMdd-HHmmss'
$out = Join-Path $ArtifactsDir "perf-p99-0177/refresh-$ts"
$log = Join-Path $out 'refresh.log'
function L($m) { $s = "$(Get-Date -Format 'HH:mm:ss') $m"; Write-Host $s; Add-Content $log $s }
function Abs($p) { if ([IO.Path]::IsPathRooted($p)) { $p } else { Join-Path $repo $p } }
$BeforeApk = Abs $BeforeApk
if (-not (Test-Path $BeforeApk)) { throw "missing $BeforeApk" }
$psoDir = Join-Path $repo 'game/Assets/_Project/Rendering/Resources/Pso'

function Assert-DevelopmentApk([string]$Path) {
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw 'Pass an existing Development APK via -DevApk, or omit -SkipDevBuild to build it.'
    }
    $aapt = Get-ChildItem (Join-Path $AndroidSdk 'build-tools/*/aapt.exe') -File |
        Sort-Object DirectoryName -Descending | Select-Object -First 1
    if (-not $aapt) { throw "aapt.exe not found in $AndroidSdk/build-tools" }
    $badging = & $aapt.FullName dump badging $Path
    if ($LASTEXITCODE -ne 0) { throw "Could not read the APK manifest: $Path (aapt exit $LASTEXITCODE)" }
    if ($badging -notcontains 'application-debuggable') {
        throw "PSO tracing requires a Development APK. The manifest is not debuggable: $Path. Omit -SkipDevBuild or provide a Development APK."
    }
}

if (-not $TraceFrom -and $SkipDevBuild) {
    if ($DevApk) { $DevApk = Abs $DevApk }
    Assert-DevelopmentApk $DevApk
}
New-Item -ItemType Directory -Force $out | Out-Null

function Build([string]$tag, [switch]$Dev) {
    $buildLog = Join-Path $out "build-$tag.log"
    pwsh -NoProfile -File scripts/unity-slot.ps1 -Acquire -Owner $Owner | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "could not acquire a Unity slot (exit $LASTEXITCODE)" }
    try {
        $a = @('-NoProfile', '-File', 'scripts/build-android.ps1', '-Tier', 'Low')
        if ($Dev) { $a += '-Development' }
        & pwsh @a *> $buildLog
        if ($LASTEXITCODE -ne 0) { throw "build $tag failed (exit $LASTEXITCODE), see build-$tag.log" }
    }
    finally { pwsh -NoProfile -File scripts/unity-slot.ps1 -Release -Owner $Owner | Out-Null }
    git checkout -- game/Assets/_Project/Rendering/Settings game/ProjectSettings 2>$null
    $apkLine = Select-String -LiteralPath $buildLog -Pattern '^APK\s+(.+\.apk) \(' | Select-Object -Last 1
    if (-not $apkLine) { throw "build $tag did not report an APK path in $buildLog" }
    $apk = $apkLine.Matches[0].Groups[1].Value
    if (-not (Test-Path -LiteralPath $apk -PathType Leaf)) { throw "build $tag APK is missing: $apk" }
    L "build $tag -> $apk"
    return $apk
}
function Phone([string]$apk, [string]$dir, [string]$runs, [string[]]$pull = @()) {
    # phone-p99 starts adb in a separate console and throws if a measurement fails.
    & "$PSScriptRoot/phone-p99.ps1" -Apk $apk -OutDir (Join-Path $out $dir) -Runs $runs -Owner $Owner -PullPso $pull
}

if ($TraceFrom) {
    New-Item -ItemType Directory -Force (Join-Path $out 'trace') | Out-Null
    Copy-Item (Join-Path $TraceFrom 'trace/*') (Join-Path $out 'trace') -Recurse -Force
    $SkipDevBuild = $true
    L "trace reused from $TraceFrom"
}
# 1. development APK
if (-not $TraceFrom) {
    if (-not $SkipDevBuild) {
        $DevApk = Build 'dev' -Dev
        Assert-DevelopmentApk $DevApk
    }
    # 2. trace on the phone
    L "trace with $DevApk"
    Phone $DevApk 'trace' 'traceA=A:pso_trace=90 pso_tag=g3a;traceB=B:pso_trace=95 pso_tag=g3b' @('g3a', 'g3b')
}
foreach ($tag in 'g3a', 'g3b') {
    $f = Join-Path $out "trace/pso_Vulkan_Low_$tag.graphicsstate"
    if (-not (Test-Path $f) -or (Get-Item $f).Length -lt 4096) { throw "trace $tag missing or empty ($f) - is the APK a Development build?" }
    $traceLog = Join-Path $out "trace/trace$($tag.Substring(2).ToUpper())/logcat.txt"
    $start = Select-String -LiteralPath $traceLog -Pattern "\[PSO\] trace start ok=True dev=True .* api=Vulkan quality=Low tag=${tag}\s*$" -ErrorAction SilentlyContinue | Select-Object -First 1
    $saved = Select-String -LiteralPath $traceLog -Pattern "\[PSO\] trace saved=True .*pso_Vulkan_Low_${tag}\.graphicsstate variants=[1-9]\d* states=[1-9]\d*" -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $start -or -not $saved -or $saved.LineNumber -le $start.LineNumber) {
        throw "Trace $tag lacks a successful Development/Vulkan/Low capture with states. See $traceLog."
    }
    L "trace ${tag}: $((Get-Item $f).Length) B; $($saved.Line)"
}

# 3. install the collections (keep .meta)
foreach ($tag in 'g3a', 'g3b') {
    $dst = Join-Path $psoDir "pso_Vulkan_Low_$tag.graphicsstate"
    Copy-Item $dst (Join-Path $out "old_pso_Vulkan_Low_$tag.graphicsstate") -ErrorAction SilentlyContinue
    Copy-Item (Join-Path $out "trace/pso_Vulkan_Low_$tag.graphicsstate") $dst -Force
}
L 'collections copied into Resources/Pso'

# 4. release APK with the new collections
if (-not $SkipAfterBuild) { $AfterApk = Build 'after' } else { $AfterApk = Abs $AfterApk }

# 5. before/after, interleaved
for ($i = 1; $i -le $Repeats; $i++) {
    Phone $BeforeApk 'runs' "before_a$i=A:spike_probe=1;before_b$i=B:spike_probe=1"
    Phone $AfterApk 'runs' "after_a$i=A:spike_probe=1;after_b$i=B:spike_probe=1"
}
$dirs = Get-ChildItem (Join-Path $out 'runs') -Directory | Sort-Object Name | ForEach-Object FullName
python tools/perf/p99_spikes.py --summary @dirs | Tee-Object (Join-Path $out 'summary.txt')
if ($LASTEXITCODE -ne 0) { throw "p99 summary failed (exit $LASTEXITCODE)" }
L "done: $out (commit game/Assets/_Project/Rendering/Resources/Pso/*.graphicsstate)"
