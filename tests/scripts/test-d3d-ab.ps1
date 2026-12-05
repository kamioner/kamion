param(
    [Parameter(Mandatory)][string]$Out,
    [ValidateSet('clean', 'nonzero', 'marker', 'timeout', 'missing', 'stale', 'launch', 'metrics')]
    [string]$Case
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/../..").Path
$scriptPath = Join-Path $repo 'scripts/d3d-ab.ps1'

if ($Case) {
    function Start-Process {
        param([string]$FilePath, [string[]]$ArgumentList, [switch]$PassThru)
        if ($FilePath -cne 'fake-player.exe' -or -not $PassThru) {
            throw 'Expected the synthetic player.'
        }
        $position = [Array]::IndexOf($ArgumentList, '-logFile')
        if ($position -lt 0) { throw 'Missing -logFile.' }
        $logPath = $ArgumentList[$position + 1].Trim('"')
        $d3d12 = '-force-d3d12' -in $ArgumentList
        if ($d3d12 -and $Case -eq 'launch') { throw 'Synthetic launch failure.' }
        if (-not ($d3d12 -and $Case -in 'missing', 'stale')) {
            $sample = if ($d3d12 -and $Case -eq 'marker') { 'Crash!!! synthetic log' } else { '[BOOT] synthetic log' }
            Set-Content -LiteralPath $logPath -Value $sample
        }

        $process = [pscustomobject]@{
            Handle = 1
            ExitCode = if ($d3d12 -and $Case -eq 'nonzero') { 7 } else { 0 }
            TimedOut = $d3d12 -and $Case -eq 'timeout'
        }
        Add-Member -InputObject $process -MemberType ScriptMethod -Name WaitForExit -Value { return -not $this.TimedOut }
        Add-Member -InputObject $process -MemberType ScriptMethod -Name Kill -Value {
            Set-Content -LiteralPath (Join-Path $Out 'killed.txt') -Value 'timeout'
            $this.TimedOut = $false
        }
        return $process
    }

    function Start-Sleep {}

    function pwsh {
        $label = $args[[Array]::IndexOf($args, '-Label') + 1]
        $global:LASTEXITCODE = @{
            'd3d12-high60-r1' = 1
            'd3d12-uncapped-r1' = 2
            'd3d11-high60-r1' = 0
            'd3d11-uncapped-r1' = 2
        }[$label]
        "Synthetic performance run: $label"
    }

    $reps = 0
    if ($Case -eq 'metrics') { $reps = 1 }
    $global:LASTEXITCODE = 0
    & $scriptPath -Exe 'fake-player.exe' -Repo $repo -Out $Out -Reps $reps -QuitCycles 1
    exit $LASTEXITCODE
}

$outPath = (New-Item -ItemType Directory -Path $Out).FullName
$cases = [ordered]@{
    clean = ''
    nonzero = 'player-exit:7'
    marker = 'crash-marker'
    timeout = 'timeout'
    missing = 'missing-log'
    stale = 'missing-log'
    launch = 'Synthetic launch failure'
    metrics = ''
}
$results = foreach ($name in $cases.Keys) {
    $dir = (New-Item -ItemType Directory -Path (Join-Path $outPath $name)).FullName
    if ($name -eq 'stale') { Set-Content -LiteralPath "$dir/d3d12-quit1.log" -Value 'previous run' }
    $output = pwsh -NoProfile -File $PSCommandPath -Out $dir -Case $name 2>&1
    $code = $LASTEXITCODE
    if ($output) { $output | Out-File "$dir/console.txt" }
    $log = Get-Content -Raw -LiteralPath "$dir/d3d-ab.log"
    $status = (Get-Content -Raw -LiteralPath "$dir/d3d-ab.status").Trim()
    $reason = $cases[$name]
    $d3d12 = @($log -split '\r?\n' | Where-Object { $_ -match ' d3d12-quit1 ' }) -join ' '
    $d3d11 = @($log -split '\r?\n' | Where-Object { $_ -match ' d3d11-quit1 ' }) -join ' '
    $metrics = @($log -split '\r?\n' | Where-Object { $_ -match ' d3d\d+-\w+-r1 ' })
    $passed = $d3d11 -match 'exit=0 crashMarker=False' -and (Test-Path -LiteralPath "$dir/d3d11-quit1.log")
    if ($reason) {
        $passed = $passed -and $code -ne 0 -and $status -eq 'D3D_DONE error' -and $d3d12.Contains($reason) -and $log.Contains('quit cycles passed=1/2 failed=1')
    } else {
        $passed = $passed -and $code -eq 0 -and $status -eq 'D3D_DONE' -and $d3d12 -match 'exit=0 crashMarker=False' -and $log.Contains('quit cycles passed=2/2 failed=0')
    }
    if ($name -eq 'timeout') { $passed = $passed -and (Test-Path -LiteralPath "$dir/killed.txt") }
    if ($name -eq 'stale') { $passed = $passed -and (Get-Content -LiteralPath "$dir/d3d12-quit1.log") -eq 'previous run' }
    if ($name -eq 'metrics') {
        $passed = $passed -and $metrics.Count -eq 4 -and ($metrics -join "`n") -match '(?s)d3d12-high60-r1 exit=1 .*d3d12-uncapped-r1 exit=2 .*d3d11-high60-r1 exit=0 .*d3d11-uncapped-r1 exit=2 '
    }
    [pscustomobject]@{ Case = $name; Code = $code; Status = $status; D3D12 = $d3d12; D3D11 = $d3d11; Passed = $passed }
}
$results | ConvertTo-Json | Set-Content -LiteralPath "$outPath/results.json"
$results | Format-Table Case, Code, Status, Passed
if ($results.Passed -contains $false) { exit 1 }
