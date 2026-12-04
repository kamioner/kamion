# Gate 3 working thresholds from docs/PERFORMANCE_BUDGETS.md.
function Test-Gate3Percentile {
    param($Value, [double]$Limit)

    $number = 0.0
    if ($Value -is [System.IConvertible] -and
        [double]::TryParse([string]$Value, [System.Globalization.NumberStyles]::Float,
            [System.Globalization.CultureInfo]::InvariantCulture, [ref]$number) -and
        [double]::IsFinite($number)) {
        return ($number -le $Limit)
    }
    return $null
}

function Get-Gate3Budget {
    param(
        [Parameter(Mandatory)] [ValidateSet('Low', 'Medium', 'High', 'Ultra')] [string]$Tier,
        [Parameter(Mandatory)] [ValidateSet(30, 60)] [int]$Fps,
        [Parameter(Mandatory)] $FrameTime,
        $PssMb
    )
    $p95 = if ($Fps -eq 30) { 34.0 } else { 17.0 }
    $p99 = if ($Fps -eq 30) { 40.0 } else { 20.0 }
    $pss = switch ($Tier) {
        'Low' { 1000 }
        'Medium' { 1200 }
        default { 2000 }
    }

    [ordered]@{
        targetFps = $Fps
        p95Ms = $p95
        p99Ms = $p99
        pssMb = $pss
        source = 'docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE)'
        p95Ok = Test-Gate3Percentile -Value $FrameTime.p95Ms -Limit $p95
        p99Ok = Test-Gate3Percentile -Value $FrameTime.p99Ms -Limit $p99
        pssOk = if ($null -ne $PssMb) { $PssMb -le $pss } else { $null }
    }
}
