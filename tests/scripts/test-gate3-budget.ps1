$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../../scripts/gate3-budget.ps1"

function Assert-Equal($Actual, $Expected, [string]$Case) {
    if ($Actual -cne $Expected) {
        throw "${Case}: expected '$Expected', got '$Actual'"
    }
}

$highRuns = @(
    @{ Frame = @{ p95Ms = 33.54; p99Ms = 33.79 }; Pss = 1670 }
    @{ Frame = @{ p95Ms = 33.62; p99Ms = 34.31 }; Pss = 1644 }
)
foreach ($run in $highRuns) {
    foreach ($tier in 'High', 'Ultra') {
        $at30 = Get-Gate3Budget -Tier $tier -Fps 30 -FrameTime $run.Frame -PssMb $run.Pss
        $at60 = Get-Gate3Budget -Tier $tier -Fps 60 -FrameTime $run.Frame -PssMb $run.Pss
        Assert-Equal $at30.targetFps 30 "$tier/30 target"
        Assert-Equal $at30.p95Ok $true "$tier/30 p95"
        Assert-Equal $at30.p99Ok $true "$tier/30 p99"
        Assert-Equal $at60.p95Ok $false "$tier/60 p95"
        Assert-Equal $at60.p99Ok $false "$tier/60 p99"
        Assert-Equal $at30.pssOk $true "$tier/30 PSS"
        Assert-Equal $at60.pssMb 2000 "$tier/60 PSS limit"
    }
}

$boundaries = @{ p95Ms = 34.0; p99Ms = 40.0 }
$low = Get-Gate3Budget -Tier Low -Fps 30 -FrameTime $boundaries -PssMb 1001
$medium = Get-Gate3Budget -Tier Medium -Fps 30 -FrameTime $boundaries -PssMb 1001
Assert-Equal $low.p95Ok $true 'Low p95 at the boundary'
Assert-Equal $low.p99Ok $true 'Low p99 at the boundary'
Assert-Equal $low.pssOk $false 'Low PSS above limit'
Assert-Equal $medium.pssOk $true 'Medium PSS below limit'
$missing = Get-Gate3Budget -Tier Ultra -Fps 60 -FrameTime @{ p95Ms = 17.0; p99Ms = 20.0 }
Assert-Equal $missing.p95Ok $true 'Ultra p95 at the boundary'
Assert-Equal $missing.p99Ok $true 'Ultra p99 at the boundary'
Assert-Equal $missing.pssOk $null 'Missing PSS'

foreach ($fps in 30, 60) {
    $limits = if ($fps -eq 30) { @{ p95Ms = 34; p99Ms = 40 } } else { @{ p95Ms = 17; p99Ms = 20 } }
    foreach ($field in 'p95Ms', 'p99Ms') {
        $flag = $field.Replace('Ms', 'Ok')
        $other = if ($field -eq 'p95Ms') { 'p99Ok' } else { 'p95Ok' }
        $frame = $limits.Clone()
        foreach ($offset in -1, 0, 1) {
            $frame[$field] = $limits[$field] + $offset
            $result = Get-Gate3Budget -Tier Low -Fps $fps -FrameTime $frame
            Assert-Equal $result[$flag] ($offset -le 0) "$fps FPS $field offset $offset"
        }

        # Exercise the shape read by gate3-run.ps1 when a JSON property is absent.
        $frame.Remove($field)
        $result = Get-Gate3Budget -Tier Low -Fps $fps -FrameTime ([pscustomobject]$frame)
        Assert-Equal $result[$flag] $null "$fps FPS missing $field"
        Assert-Equal $result[$other] $true "$fps FPS other percentile with missing $field"

        foreach ($invalid in $null, [double]::NaN, [double]::PositiveInfinity, [double]::NegativeInfinity, '', 'not a number', '1e999', $false, @(1)) {
            $frame[$field] = $invalid
            $result = Get-Gate3Budget -Tier Low -Fps $fps -FrameTime ([pscustomobject]$frame)
            Assert-Equal $result[$flag] $null "$fps FPS invalid $field ($invalid)"
            Assert-Equal $result[$other] $true "$fps FPS other percentile with invalid $field ($invalid)"
        }
    }
}
Write-Host 'PASS: G3 mobile budgets (30/60 FPS, percentile boundaries and UNKNOWN, PSS tiers and missing PSS)'
