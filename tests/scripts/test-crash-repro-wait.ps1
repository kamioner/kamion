param(
    [string]$Case,
    [string]$FixtureDir
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$root = (Resolve-Path "$PSScriptRoot/../..").Path

if (-not $Case) {
    $cases = @(
        @{ Name = 'free'; Code = 0; Rows = 2; Trace = 'Acquire > Start@0 > Start@3 > Release' }
        @{ Name = 'cleared'; Code = 0; Rows = 1; Trace = 'Acquire > Start@10 > Release' }
        @{ Name = 'busy'; Code = 1; Rows = 0; Trace = 'Acquire > Release'; Error = 'run 1/2.*timeout.*987' }
        @{ Name = 'busy-no-slot'; Code = 1; Rows = 0; Trace = ''; Error = 'run 1/2.*timeout.*987' }
        @{ Name = 'free-no-slot'; Code = 0; Rows = 2; Trace = 'Start@0 > Start@3' }
        @{ Name = 'busy-zero-wait'; Code = 1; Rows = 0; Trace = 'Acquire > Release'; Error = 'run 1/2.*timeout.*987' }
        @{ Name = 'busy-on-next-run'; Code = 1; Rows = 1; Trace = 'Acquire > Start@0 > Release'; Error = 'run 2/3.*timeout.*987' }
        @{ Name = 'busy-during-gpu-query'; Code = 1; Rows = 0; Trace = 'Acquire > Release'; Error = 'run 1/2.*timeout.*987' }
    )
    $artifactRoot = Join-Path $root 'artifacts'
    $fixtures = Join-Path $artifactRoot "crash-repro-wait-test-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $fixtures | Out-Null
    $failures = 0
    try {
        foreach ($spec in $cases) {
            $dir = Join-Path $fixtures $spec.Name
            New-Item -ItemType Directory -Path $dir | Out-Null
            pwsh -NoProfile -File $PSCommandPath -Case $spec.Name -FixtureDir $dir *> "$dir/run.log"
            $code = $LASTEXITCODE
            $trace = (Get-Content -LiteralPath "$dir/trace.txt") -join ' > '
            $rows = @(if (Test-Path -LiteralPath "$dir/runs.csv") { Import-Csv -LiteralPath "$dir/runs.csv" })
            $log = Get-Content -LiteralPath "$dir/run.log" -Raw
            $diagnosis = if ($spec.Error) { [bool]($log -match $spec.Error) } else { $true }
            $otherAtStart = @(Select-String -LiteralPath "$dir/trace.txt" -SimpleMatch 'ForeignAtStart').Count
            $reportedForeign = @($rows | Where-Object otherKamionStart -ne 0).Count
            $pass = $code -eq $spec.Code -and $trace -eq $spec.Trace -and
                $rows.Count -eq $spec.Rows -and $diagnosis -and $otherAtStart -eq 0 -and $reportedForeign -eq 0
            if (-not $pass) { $failures++ }
            $result = if ($pass) { 'PASS' } else { 'FAIL' }
            $diagnosticLine = [regex]::Match($log, 'run \d+/\d+: [^\r\n]+').Value
            "$result $($spec.Name) | exit=$code | rows=$($rows.Count) | foreign_at_start=$otherAtStart | $trace | $diagnosticLine"
        }
    } finally {
        $resolvedFixtures = (Resolve-Path -LiteralPath $fixtures).Path
        if ((Split-Path -Parent $resolvedFixtures) -eq (Resolve-Path -LiteralPath $artifactRoot).Path) {
            Remove-Item -LiteralPath $resolvedFixtures -Recurse -Force
        }
    }
    if ($failures) { exit 1 }
    exit 0
}

$traceFile = Join-Path $FixtureDir 'trace.txt'
New-Item -ItemType File -Path $traceFile | Out-Null
$fakeExe = Join-Path $FixtureDir 'fake.exe'
Set-Content -LiteralPath $fakeExe 'Fixture only. This file is never executed.'
$env:USERPROFILE = $FixtureDir
$clock = @{ Seconds = 0; GpuQueries = 0 }

function git { "worktree $FixtureDir" }
function Add-Type { }
function nvidia-smi { $clock.GpuQueries++ }
function Get-Date {
    param([string]$Format)
    if ($Format) { return '20261210-000000' }
    ([datetime]'2026-12-10T00:00:00Z').AddSeconds($clock.Seconds)
}
function Start-Sleep {
    param([double]$Seconds, [double]$Milliseconds)
    $clock.Seconds += $Seconds + $Milliseconds / 1000
}
function Get-Process {
    param([string]$Name)
    if ($Name -ne 'Kamion') { return }
    if ($Case -in 'busy','busy-no-slot','busy-zero-wait' -or
        ($Case -eq 'cleared' -and $clock.Seconds -lt 10) -or
        ($Case -eq 'busy-on-next-run' -and $clock.Seconds -ge 3) -or
        ($Case -eq 'busy-during-gpu-query' -and $clock.GpuQueries -gt 0)) {
        $foreign = [pscustomobject]@{ Id = 987 }
        $foreign | Add-Member -MemberType ScriptMethod -Name Kill -Value { Add-Content -LiteralPath $traceFile 'ForeignKill' }
        $foreign | Add-Member -MemberType ScriptMethod -Name CloseMainWindow -Value { Add-Content -LiteralPath $traceFile 'ForeignClose' }
        $foreign
    }
}
function Stop-Process { Add-Content -LiteralPath $traceFile 'Stop-Process' }
function pwsh {
    if ('-Acquire' -in $args) { Add-Content -LiteralPath $traceFile 'Acquire' }
    elseif ('-Release' -in $args) { Add-Content -LiteralPath $traceFile 'Release' }
    else { throw "Unexpected subprocess: $args" }
    $script:LASTEXITCODE = 0
}
function Start-Process {
    param([string]$FilePath, [string[]]$ArgumentList, [switch]$PassThru)
    if (Get-Process Kamion) { Add-Content -LiteralPath $traceFile 'ForeignAtStart' }
    Add-Content -LiteralPath $traceFile "Start@$($clock.Seconds)"
    $player = [pscustomobject]@{ HasExited = $true; MainWindowHandle = [IntPtr]::Zero; ExitCode = 0; Id = 988 }
    $player | Add-Member -MemberType ScriptMethod -Name Refresh -Value { }
    $player | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value { $true }
    $player
}

$runs = switch ($Case) { 'cleared' { 1 } 'busy-on-next-run' { 3 } default { 2 } }
$waitMinutes = if ($Case -eq 'busy-zero-wait') { 0 } else { 0.25 }
& "$root/scripts/crash-repro.ps1" -Exe $fakeExe -OutDir $FixtureDir -Runs $runs -WaitMinutes $waitMinutes `
    -NoSlot:($Case -in 'free-no-slot','busy-no-slot')
