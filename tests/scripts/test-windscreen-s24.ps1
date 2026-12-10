$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$root = (Resolve-Path "$PSScriptRoot/../..").Path
$artifactRoot = Join-Path $root 'artifacts'
$fixture = Join-Path $artifactRoot "windscreen-s24-test-$([guid]::NewGuid().ToString('N'))"
$previousPath = $env:PATH
$failures = 0

New-Item -ItemType Directory -Path "$fixture/tools/qa", "$fixture/scripts" | Out-Null
try {
    Copy-Item -LiteralPath "$root/tools/qa/windscreen_s24.ps1" -Destination "$fixture/tools/qa"
    Set-Content -LiteralPath "$fixture/scripts/unity-slot.ps1" @'
param([switch]$Acquire, [switch]$Release, [string]$Pool, [string]$Owner)
if ($Acquire) {
    $code = [int](Get-Content -LiteralPath 'acquire-code.txt')
    Add-Content -LiteralPath 'calls.txt' "Acquire($code)"
    "Fixture slot code $code"
    exit $code
}
if ($Release) { Add-Content -LiteralPath 'calls.txt' 'Release' }
'@
    Set-Content -LiteralPath "$fixture/scripts/visual-qa.ps1" @'
param([string]$Scene, [string]$Tier, [string]$Lighting, [string]$Cameras,
      [string]$OutputDir, [string]$BuildTarget, [switch]$Pc)
if ($Tier -ne 'High' -or $Cameras -ne 'cab-driver,cab-dash') { exit 91 }
Add-Content -LiteralPath 'calls.txt' "VQA-$Lighting"
if ($Lighting -eq 'overcast') { exit ([int](Get-Content -LiteralPath 'overcast-code.txt')) }
'@
    Set-Content -LiteralPath "$fixture/scripts/build-lab.ps1" "Add-Content -LiteralPath 'calls.txt' 'Lab'"
    Set-Content -LiteralPath "$fixture/scripts/test.ps1" "Add-Content -LiteralPath 'calls.txt' 'EditMode'"
    Set-Content -LiteralPath "$fixture/scripts/env.ps1" @'
function Invoke-UnityBatch {
    Add-Content -LiteralPath 'calls.txt' 'Truck'
    return 0
}
'@
    # Intercept native git even though the runner executes in a clean pwsh process.
    Set-Content -LiteralPath "$fixture/git.cmd" @'
@echo off
echo %1>>calls.txt
exit /b 0
'@
    $env:PATH = "$fixture$([IO.Path]::PathSeparator)$previousPath"

    $phaseCalls = @{
        vqa = @('VQA-clear', 'VQA-overcast')
        lab = @('Lab')
        truck = @('Truck', 'Lab')
        editmode = @('EditMode')
    }
    $cases = foreach ($phase in 'vqa', 'lab', 'truck', 'editmode') {
        @{ Phase = $phase; Tag = 'denied'; Acquire = 17; Overcast = 0; Code = 17 }
        @{ Phase = $phase; Tag = 'ok'; Acquire = 0; Overcast = 0; Code = 0 }
    }
    $cases += @{ Phase = 'vqa'; Tag = 'overcast-error'; Acquire = 0; Overcast = 23; Code = 23 }

    $run = Join-Path $fixture 'artifacts/windscreen-s24/run'
    New-Item -ItemType Directory -Path $run | Out-Null
    foreach ($case in $cases) {
        Set-Content -LiteralPath "$fixture/acquire-code.txt" $case.Acquire
        Set-Content -LiteralPath "$fixture/overcast-code.txt" $case.Overcast
        Set-Content -LiteralPath "$fixture/calls.txt" -Value ''
        $name = "$($case.Phase)-$($case.Tag)"
        Set-Content -LiteralPath "$run/$name.exit" 'exit=99'

        $output = pwsh -NoProfile -File "$fixture/tools/qa/windscreen_s24.ps1" `
            -Phase $case.Phase -Tag $case.Tag -Tiers High -Lightings clear,overcast 2>&1
        $code = $LASTEXITCODE
        $marker = Get-Content -LiteralPath "$run/$name.exit" -ErrorAction SilentlyContinue
        $slotLog = Get-Content -LiteralPath "$run/$name.slot.log" -ErrorAction SilentlyContinue
        $calls = @(Get-Content -LiteralPath "$fixture/calls.txt" | Where-Object { $_ })
        $expectedCalls = @("Acquire($($case.Acquire))")
        $diagnosis = ''
        $diagnosisOk = $true
        if ($case.Acquire -eq 0) {
            # Only the cleanup operations must follow the phase. Their relative order is implementation detail.
            $expectedCalls += $phaseCalls[$case.Phase]
            $expectedCalls += @('Release', 'checkout')
            $callsMatch = ($calls.Count -eq $expectedCalls.Count) -and
                (($calls[0..($calls.Count - 3)] -join ',') -ceq ($expectedCalls[0..($expectedCalls.Count - 3)] -join ',')) -and
                (($calls[-2..-1] | Sort-Object) -join ',' -ceq 'checkout,Release')
        } else {
            $callsMatch = ($calls -join ',') -ceq ($expectedCalls -join ',')
            $diagnosis = $output -join ' '
            $diagnosisOk = $diagnosis -match 'slot.*17' -and $diagnosis -like "*$name*"
        }
        $passed = $callsMatch -and $diagnosisOk -and $code -eq $case.Code -and
            $marker -eq "exit=$($case.Code)" -and $slotLog -eq "Fixture slot code $($case.Acquire)"
        if (-not $passed) { $failures++ }
        [pscustomobject]@{
            Case = $name
            Passed = $passed
            Code = $code
            Marker = $marker
            Calls = $calls
            Diagnosis = $diagnosis
        } | ConvertTo-Json -Compress
    }
} finally {
    $env:PATH = $previousPath
    $resolvedFixture = (Resolve-Path -LiteralPath $fixture).Path
    if ((Split-Path -Parent $resolvedFixture) -eq (Resolve-Path -LiteralPath $artifactRoot).Path) {
        Remove-Item -LiteralPath $resolvedFixture -Recurse -Force
    }
}
if ($failures -ne 0) { exit 1 }
