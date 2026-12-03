# Windows offline regression tests. No Unity, adb or shared locks.
param([string]$OutDir = '')
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/../..").Path
. "$repo/scripts/env.ps1"
if (-not $OutDir) { $OutDir = Join-Path $repo "artifacts/test-phone-tools/$([guid]::NewGuid())" }
New-Item -ItemType Directory -Force $OutDir | Out-Null
$OutDir = (Resolve-Path -LiteralPath $OutDir).Path
$gate = Join-Path $repo 'scripts/gate12-phone.ps1'
$ps = (Get-Process -Id $PID).Path

# Load just Wait-Device. Running the phone script would take the shared lock.
$phoneAst = [System.Management.Automation.Language.Parser]::ParseFile(
    "$repo/tools/perf/phone-p99.ps1", [ref]$null, [ref]$null)
$waitDevice = $phoneAst.Find({
    param($node)
    $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Wait-Device'
}, $false).Body.GetScriptBlock()

foreach ($startError in 'adb start-server failed (exit 1)', 'adb start-server timed out') {
    & {
        $events = [System.Collections.Generic.List[string]]::new()
        $messages = [System.Collections.Generic.List[string]]::new()
        $adb = 'Invoke-TestAdb'
        $Serial = 'fixture'
        function Start-AdbServer {
            $events.Add('start-server')
            if ($events.Count -eq 1) { throw $startError }
        }
        function Invoke-TestAdb { $events.Add($args -join ' '); 'device' }
        function Start-Sleep { param($Seconds) $events.Add("sleep $Seconds") }
        function L($m) { $messages.Add($m) }
        try { & $waitDevice }
        catch { throw "Wait-Device aborted after [$($events -join ', ')]: $($_.Exception.Message)" }
        if (($events -join ', ') -ne 'start-server, sleep 30, start-server, -s fixture get-state' -or
            $messages.Count -ne 1 -or -not $messages[0].Contains($startError)) {
            throw "Incorrect recovery from ${startError}: [$($events -join ', ')] [$messages]"
        }
        Write-Host "PASS Wait-Device recovers after $startError (2 starts, 1 state check, 1 sleep)"
    }
}
& {
    $starts = [System.Collections.Generic.List[int]]::new()
    $sleeps = [System.Collections.Generic.List[int]]::new()
    $messages = [System.Collections.Generic.List[string]]::new()
    $adb = 'Invoke-TestAdb'
    function Start-AdbServer {
        $starts.Add($starts.Count + 1)
        throw "adb start-server failure $($starts.Count)"
    }
    function Invoke-TestAdb { throw 'get-state was called after a failed start' }
    function Start-Sleep { param($Seconds) $sleeps.Add($Seconds) }
    function L($m) { $messages.Add($m) }
    $failure = try { & $waitDevice } catch { $_.Exception.Message }
    if ($starts.Count -ne 20 -or $sleeps.Count -ne 19 -or @($sleeps | Where-Object { $_ -ne 30 }).Count -ne 0 -or
        $messages.Count -ne 20 -or $failure -notmatch 'failure 20$' -or
        $messages[-1] -notmatch 'failure 20' -or $messages[-1] -match 'retry') {
        throw "Incorrect retry exhaustion: $($starts.Count) starts, $($sleeps.Count) sleeps, $($messages.Count) log entries, [$failure]"
    }
    Write-Host 'PASS Wait-Device reports the last cause after 20 starts, 19 sleeps and 20 log entries'
}

# Every Gate12 invocation is a DryRun, including tests of invalid arguments.
$null = & $ps -NoProfile -File $gate -SkipInstall -Only s080_solo_1,s080_40t -DryRun -OutDir "$OutDir/file"
if ($LASTEXITCODE) { throw 'Gate12 -File failed' }
$null = & $gate -SkipInstall -Only @('s080_solo_1', 's080_40t') -DryRun -OutDir "$OutDir/array" 6>&1
if ($LASTEXITCODE) { throw 'Gate12 PowerShell array failed' }
foreach ($form in 'file', 'array') {
    $plan = Get-Content "$OutDir/$form/gate12-phone.log" | Select-String 'Low/30:'
    if ($plan.Line -notmatch 'Low/30: s080_solo_1\(70s\) s080_40t\(120s\)$') { throw "Incorrect Gate12 plan ($form): $plan" }
    Write-Host "PASS Gate12 ($form) selects both runs"
}
$message = & $ps -NoProfile -File $gate -SkipInstall -Only s080_solo_1,typo -DryRun -OutDir "$OutDir/unknown" 2>&1
if ($LASTEXITCODE -eq 0 -or "$message" -notmatch 'Unknown -Only run') { throw 'Gate12 accepted a typo' }
Write-Host 'PASS Gate12 rejects unknown names'
$null = & $ps -NoProfile -File $gate -SkipInstall -IncludeS24 -Only s080_40t -DryRun -OutDir "$OutDir/skip-empty"
$plan = Get-Content "$OutDir/skip-empty/gate12-phone.log" -Raw
if ($LASTEXITCODE -ne 0 -or $plan -notmatch 'Low/30: s080_40t' -or $plan -match 'High/60:') {
    throw 'Gate12 included a device without a matching run'
}
Write-Host 'PASS Gate12 omits devices with zero selected runs'

$lock = Join-Path $OutDir 'PHONE_RUN'
$slots = Join-Path $OutDir 'unity-slots'
New-Item -ItemType Directory -Force $slots | Out-Null
New-Item -ItemType File -Force $lock, "$slots/test.slot" | Out-Null
& {
    function Get-Process { param($Name, $ErrorAction) }
    try { Assert-PhoneRunReady $lock; throw 'expected slot rejection' }
    catch { if ($_ -notmatch '1 Unity slot\(s\), 0 Unity process') { throw } }
    Remove-Item -LiteralPath "$slots/test.slot"
    Assert-PhoneRunReady $lock
}
Write-Host 'PASS phone guard rejects a reserved slot and accepts the idle state'
& {
    function Get-Process { param($Name, $ErrorAction) [pscustomobject]@{ ProcessName = 'Unity' } }
    try { Assert-PhoneRunReady $lock; throw 'expected process rejection' }
    catch { if ($_ -notmatch '0 Unity slot\(s\), 1 Unity process') { throw } }
}
Write-Host 'PASS phone guard rejects an active editor without a slot'

# Package only a test manifest through the installed Android SDK.
$aapt = Get-ChildItem "$AndroidSdk/build-tools/*/aapt.exe" -File |
    Sort-Object DirectoryName -Descending | Select-Object -First 1
$platform = Get-Item "$AndroidSdk/platforms/android-36/android.jar"
$manifest = Join-Path $OutDir 'AndroidManifest.xml'
$apk = Join-Path $OutDir 'fixture-dev.apk'
@'
<manifest xmlns:android="http://schemas.android.com/apk/res/android" package="test.kamion.offline">
  <application android:debuggable="false" />
</manifest>
'@ | Set-Content -LiteralPath $manifest
& $aapt.FullName package -f -M $manifest -I $platform.FullName -F $apk
if ($LASTEXITCODE) { throw 'failed to package the test manifest' }

$fixture = Join-Path $OutDir 'pso fixture'
$perf = Join-Path $fixture 'tools/perf'
$fixtureScripts = Join-Path $fixture 'scripts'
New-Item -ItemType Directory -Force $perf, $fixtureScripts | Out-Null
$refresh = Join-Path $perf 'pso-refresh.ps1'
Copy-Item -LiteralPath "$repo/tools/perf/pso-refresh.ps1" -Destination $refresh
'throw "Phone calls are disabled in this fixture"' | Set-Content "$perf/phone-p99.ps1"
@'
$AndroidSdk = $env:B116_TEST_SDK
$ArtifactsDir = Join-Path $PSScriptRoot '../artifacts'
'@ | Set-Content "$fixtureScripts/env.ps1"
$env:B116_TEST_SDK = $AndroidSdk
$message = & $ps -NoProfile -File $refresh -BeforeApk $apk -SkipDevBuild -DevApk $apk 2>&1
if ($LASTEXITCODE -eq 0 -or "$message" -notmatch 'manifest is not debuggable') { throw "Release APK passed PSO preflight: $message" }
Write-Host 'PASS PSO preflight rejects a release manifest even with a -dev filename'

$devApk = Join-Path $OutDir 'debuggable fixture.apk'
(Get-Content -LiteralPath $manifest -Raw).Replace('debuggable="false"', 'debuggable="true"') |
    Set-Content -LiteralPath $manifest
& $aapt.FullName package -f -M $manifest -I $platform.FullName -F $devApk
if ($LASTEXITCODE) { throw 'failed to package the debuggable test manifest' }
$message = & $ps -NoProfile -File $refresh -BeforeApk $apk -SkipDevBuild -DevApk $devApk 2>&1
if ($LASTEXITCODE -eq 0 -or "$message" -notmatch 'Phone calls are disabled in this fixture') {
    throw "Debuggable manifest did not reach the stub phone runner: $message"
}
Write-Host 'PASS a debuggable manifest reaches the stub phone runner'

$traceFrom = Join-Path $fixture 'previous'
$traceDir = Join-Path $traceFrom 'trace/traceA'
New-Item -ItemType Directory -Force $traceDir | Out-Null
[IO.File]::WriteAllBytes((Join-Path $traceFrom 'trace/pso_Vulkan_Low_g3a.graphicsstate'), [byte[]]::new(4096))
@'
[PSO] trace start ok=True dev=False (90 s) api=Vulkan quality=Low tag=g3a
[PSO] trace saved=True /test/pso_Vulkan_Low_g3a.graphicsstate variants=0 states=0 t=90.0
'@ | Set-Content "$traceDir/logcat.txt"
$message = & $ps -NoProfile -File $refresh -BeforeApk $apk -TraceFrom $traceFrom 2>&1
if ($LASTEXITCODE -eq 0 -or "$message" -notmatch 'lacks a successful Development/Vulkan/Low capture') {
    throw "Unsupported trace passed PSO preflight: $message"
}
Write-Host 'PASS PSO reuse rejects a collection without a valid Development trace'
