# Offline integration test for both Build #12 stages.
param([switch]$Observe, [string]$ResultFile)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/../..").Path
$artifacts = Join-Path $repo 'artifacts'
$fixture = Join-Path $artifacts ('test-build-12-' + [guid]::NewGuid().ToString('N'))
$revision = 'a' * 40
$validStamp = @{ revision = $revision; library = 'fixture-library'; seeds = 'fixture-seed' }
$validJson = ConvertTo-Json -InputObject $validStamp -Compress
$calls = [Collections.Generic.List[string]]::new()
$preflightCalls = [Collections.Generic.List[string]]::new()
$gitCalls = [Collections.Generic.List[string]]::new()

function git {
    $command = $args -join ' '
    $gitCalls.Add($command)
    $global:LASTEXITCODE = 0
    switch ($command) {
        'rev-parse --path-format=absolute --git-common-dir' { "$fixture/fake-main/.git" }
        'branch --show-current' { 'build12-s25' }
        'status --porcelain' { }
        'rev-parse HEAD' { $revision }
        default { throw "Unexpected git: $command" }
    }
}

function uv {
    $command = $args -join ' '
    if ($command -cne "run --no-project python -B scripts/build12-scope.py --stage $stage --mode scenes") {
        throw "Unexpected uv: $command"
    }
    $preflightCalls.Add($command)
    $global:LASTEXITCODE = 0
    $plan | ConvertTo-Json -Compress
}

function pwsh {
    $calls.Add(($args -join ' '))
    $global:LASTEXITCODE = 0
}

$cases = @(
    @{ Name = 'no-stamp'; Error = 'Brak' }
    @{ Name = 'empty'; Json = ''; Error = 'JSON' }
    @{ Name = 'whitespace'; Json = " `n"; Error = 'JSON' }
    @{ Name = 'malformed'; Json = '{"revision":'; Error = 'JSON' }
    @{ Name = 'trailing-comma'; Json = '{"revision":"' + $revision + '",}'; Error = 'JSON' }
    @{ Name = 'missing-revision'; Json = '{"library":"fixture-library","seeds":"fixture-seed"}'; Error = 'revision' }
    @{ Name = 'wrong-key-case'; Json = $validJson.Replace('"revision"', '"Revision"'); Error = 'revision' }
    @{ Name = 'null-revision'; Json = '{"revision":null}'; Error = 'revision' }
    @{ Name = 'array-revision'; Json = '{"revision":["' + $revision + '"]}'; Error = 'revision' }
    @{ Name = 'array-root'; Json = "[$validJson]"; Error = 'revision' }
    @{ Name = 'wrong-revision'; Json = $validJson.Replace($revision, ('b' * 40)); Error = 'HEAD' }
    @{ Name = 'short-revision'; Json = $validJson.Replace($revision, $revision.Substring(0, 9)); Error = 'HEAD' }
    @{ Name = 'valid'; Json = $validJson; Delegates = $true }
    @{ Name = 'scenes-only'; PreflightOnly = $true }
    @{ Name = 'what-if'; PreflightOnly = $true }
)

try {
    $null = New-Item -ItemType Directory -Force "$fixture/scripts", "$fixture/fake-main"
    $wrapper = "$fixture/scripts/build-12.ps1"
    Copy-Item -LiteralPath "$repo/scripts/build-12.ps1" -Destination $wrapper

    $results = foreach ($stage in 1, 2) {
        $plan = @{
            expectedCount = @(68, 81)[$stage - 1]
            regionsFile = "Data/build_regions.d67-etap$stage.json"
            regionsArgument = if ($stage -eq 2) { 'd67-full,fixture-stage1' }
        }
        $stampPath = "artifacts/build12-s25/run/etap$stage/reimport/$revision/reimport.complete"
        $stamp = Join-Path $fixture $stampPath
        $null = New-Item -ItemType Directory -Force (Split-Path -Parent $stamp)
        $expectedBuild = "-NoProfile -File scripts/build-windows.ps1 -Slot -SlotOwner build12-s25-player -RegionsFile $($plan.regionsFile)"
        if ($plan.regionsArgument) { $expectedBuild += " -Regions $($plan.regionsArgument)" }
        $expectedCalls = @(
            '-NoProfile -File scripts/cab-lod0.ps1 -Require'
            '-NoProfile -File scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner build12-s25-player'
            $expectedBuild
            '-NoProfile -File scripts/unity-slot.ps1 -Release -Pool heavy -Owner build12-s25-player'
        ) -join "`n"

        foreach ($case in $cases) {
            if ($case.ContainsKey('Json')) {
                [IO.File]::WriteAllText($stamp, $case.Json)
            } elseif (Test-Path -LiteralPath $stamp) {
                Remove-Item -LiteralPath $stamp
            }
            $arguments = switch ($case.Name) {
                'scenes-only' { if ($stage -eq 2) { @{ Stage = $stage } } else { @{} } }
                'what-if' { @{ Stage = $stage; Build = $true; WhatIf = $true } }
                default { @{ Stage = $stage; Build = $true } }
            }
            $calls.Clear()
            $gitCalls.Clear()
            $preflightCalls.Clear()
            $errorMessage = $null
            $output = $null
            try { $output = (& $wrapper @arguments 6>&1) -join "`n" }
            catch { $errorMessage = $_.Exception.Message }

            $passed = $preflightCalls.Count -eq 1
            if ($case.Error) {
                $passed = $passed -and $calls.Count -eq 0 -and $errorMessage -and
                    $errorMessage.Contains($stampPath) -and $errorMessage.Contains($case.Error)
            } else {
                $passed = $passed -and -not $errorMessage -and
                    $output.Contains("Etap $stage. $($plan.expectedCount) regionów")
            }
            if ($case.PreflightOnly) {
                $passed = $passed -and $calls.Count -eq 0 -and $gitCalls.Count -eq 0
            }
            if ($case.Delegates) {
                $passed = $passed -and ($calls -join "`n") -ceq $expectedCalls
            }

            [pscustomobject]@{
                stage = $stage
                case = $case.Name
                passed = [bool]$passed
                buildCalls = @($calls | Where-Object { $_ -like '*scripts/build-windows.ps1 *' }).Count
                dependentCalls = $calls.ToArray()
                error = $errorMessage
                output = $output
            }
        }
    }
    if ($ResultFile) {
        $results | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $ResultFile -Encoding utf8
    }
    $failed = @($results | Where-Object { -not $_.passed })
    $results | Format-Table stage, case, passed, buildCalls, error -AutoSize
    Write-Host "Passed $($results.Count - $failed.Count)/$($results.Count)"
    if ($failed.Count -and -not $Observe) {
        throw "$($failed.Count) of $($results.Count) Build #12 cases failed."
    }
}
finally {
    $resolved = (Resolve-Path -LiteralPath $fixture).Path
    if ($resolved -eq $fixture -and $resolved.StartsWith((Join-Path $artifacts 'test-build-12-'))) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
