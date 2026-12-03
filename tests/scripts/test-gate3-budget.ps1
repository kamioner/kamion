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
Write-Host 'PASS: G3 mobile budgets (30/60 FPS, PSS tiers and missing PSS)'
