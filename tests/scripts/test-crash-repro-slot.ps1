$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$root = (Resolve-Path "$PSScriptRoot/../..").Path
$fixtures = Join-Path $root "artifacts/crash-repro-slot-test-$([guid]::NewGuid().ToString('N'))"
$originalProfile = $env:USERPROFILE
$failures = 0

# Only the fixture slot script runs as a native subprocess. The player and GPU calls stay in memory.
function git { "worktree $fixtures" }
function Add-Type { }
function Get-Process { }
function nvidia-smi { }
function Start-Sleep { }
function Start-Process {
    Add-Content -LiteralPath $trace 'Start'
    if ($case.ThrowOnStart) { throw 'Fixture: Start-Process failed.' }

    $player = [pscustomobject]@{
        HasExited = $true
        MainWindowHandle = [IntPtr]::Zero
        ExitCode = 0
        Id = -1
    }
    $player | Add-Member -MemberType ScriptMethod -Name Refresh -Value { }
    $player | Add-Member -MemberType ScriptMethod -Name WaitForExit -Value { $true }
    $player
}

New-Item -ItemType Directory -Path "$fixtures/scripts" | Out-Null
try {
    $env:USERPROFILE = $fixtures
    Set-Content -LiteralPath "$fixtures/fake.exe" 'Fixture only. This file is never executed.'
    Set-Content -LiteralPath "$fixtures/scripts/unity-slot.ps1" @'
param([switch]$Acquire, [switch]$Release, [string]$Pool, [string]$Owner)
$trace = Join-Path $PSScriptRoot '../trace.txt'
if ($Pool -ne 'heavy' -or $Owner -ne 'crash-diag-s23') { throw 'Unexpected slot arguments.' }
if ($Acquire) {
    $code = [int](Get-Content (Join-Path $PSScriptRoot '../acquire-code.txt'))
    Add-Content -LiteralPath $trace "Acquire($code)"
    exit $code
}
if ($Release) { Add-Content -LiteralPath $trace 'Release' }
'@

    $cases = @(
        @{ Name = 'success'; AcquireCode = 0; NoSlot = $false; Expected = 'Acquire(0) > Start > Release'; Error = $null }
        @{ Name = 'denied'; AcquireCode = 7; NoSlot = $false; Expected = 'Acquire(7)'; Error = 'acquire.*heavy.*7' }
        @{ Name = 'no-slot'; AcquireCode = 7; NoSlot = $true; Expected = 'Start'; Error = $null }
        @{ Name = 'start-error'; AcquireCode = 0; NoSlot = $false; ThrowOnStart = $true
           Expected = 'Acquire(0) > Start > Release'; Error = 'Fixture: Start-Process failed' }
    )
    $trace = Join-Path $fixtures 'trace.txt'
    foreach ($case in $cases) {
        Set-Content -LiteralPath "$fixtures/acquire-code.txt" $case.AcquireCode
        Clear-Content -LiteralPath $trace -ErrorAction SilentlyContinue
        $caught = $null
        try {
            & "$root/scripts/crash-repro.ps1" -Exe "$fixtures/fake.exe" -OutDir "$fixtures/$($case.Name)" `
                -Runs 1 -NoSlot:$case.NoSlot 6>$null | Out-Null
        } catch {
            $caught = $_.Exception.Message
        }
        $actual = (Get-Content -LiteralPath $trace -ErrorAction SilentlyContinue) -join ' > '
        $errorMatches = if ($case.Error) { $caught -match $case.Error } else { $null -eq $caught }
        $result = if ($actual -eq $case.Expected -and $errorMatches) { 'PASS' } else { 'FAIL' }
        if ($result -eq 'FAIL') { $failures++ }
        $errorText = if ($caught) { $caught } else { '(none)' }
        "$result $($case.Name) | $actual | $errorText"
    }
} finally {
    $env:USERPROFILE = $originalProfile
    $resolvedFixtures = (Resolve-Path -LiteralPath $fixtures).Path
    $artifactRoot = (Resolve-Path -LiteralPath "$root/artifacts").Path
    if ((Split-Path -Parent $resolvedFixtures) -eq $artifactRoot) {
        Remove-Item -LiteralPath $resolvedFixtures -Recurse -Force
    }
}

if ($failures -ne 0) { exit 1 }
