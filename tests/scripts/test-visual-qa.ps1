# Offline integration test. The copied wrapper uses a fake Unity process.
param([switch]$Observe, [string]$Wrapper)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$repo = (Resolve-Path "$PSScriptRoot/../..").Path
$scratch = [IO.Path]::GetFullPath((Join-Path $repo 'artifacts'))
$fixture = Join-Path $scratch ('test-visual-qa-' + [guid]::NewGuid().ToString('N'))
$scripts = Join-Path $fixture 'scripts'
New-Item -ItemType Directory -Path $scripts -Force | Out-Null
$originalMatrix = $env:KAMION_QA_NAV_MATRIX

try {
    if (-not $Wrapper) { $Wrapper = "$repo/scripts/visual-qa.ps1" }
    Copy-Item -LiteralPath $Wrapper -Destination (Join-Path $scripts 'visual-qa.ps1')
    Copy-Item -LiteralPath "$repo/scripts/visual-qa-materials.ps1" -Destination $scripts
    @'
$ProjectPath = Split-Path $PSScriptRoot
$ArtifactsDir = $ProjectPath
$LogsDir = $ProjectPath
function Get-Timestamp { 'fake-qa' }
function Show-UnityLogErrors([string]$LogFile) {}
function Write-FakePng($Path) {
    $png = [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jYgAAAABJRU5ErkJggg==')
    [IO.File]::WriteAllBytes($Path, $png)
}
function Invoke-UnityBatch {
    param($LogFile, $Arguments, $BuildTarget)
    $dest = $Arguments[[array]::IndexOf($Arguments, '-qaOutput') + 1]
    $case = Split-Path -Leaf $dest
    New-Item -ItemType Directory -Path $dest -Force | Out-Null
    $result = 'VISUALQA_RESULT: OK rendered=2'
    if ($case -like 'matrix-*') {
        $result = 'VISUALQA_RESULT: OK rendered=9'
        foreach ($size in '1280x720', '1920x1080', '2560x1080') {
            foreach ($light in 'clear', 'overcast', 'night') {
                $variant = Join-Path $dest "$size-$light"
                New-Item -ItemType Directory -Path $variant | Out-Null
                if ($case -ne 'matrix-missing' -or $variant -notlike '*2560x1080-night') {
                    Write-FakePng (Join-Path $variant 'cab-driver.png')
                }
            }
        }
        if ($case -eq 'matrix-missing') {
            Write-FakePng (Join-Path $dest '1280x720-clear/cab-dash.png')
        }
    } else {
        Write-FakePng (Join-Path $dest 'cab-driver.png')
        if ($case -like '*-complete' -or $case -in 'no-count', 'zero-count', 'other-crash', 'mono-before', 'mono-crash', 'd3d-other') {
            Write-FakePng (Join-Path $dest 'cab-dash.png')
        }
        if ($case -eq 'empty-file') { New-Item -ItemType File -Path (Join-Path $dest 'cab-dash.png') | Out-Null }
        if ($case -like '*-envcube') { Write-FakePng (Join-Path $dest 'cab-driver_envcube.png') }
        if ($case -eq 'plain-mask') { Write-FakePng (Join-Path $dest 'cab-driver_mask.png') }
        if ($case -eq 'plain-mirror') { Write-FakePng (Join-Path $dest 'mirror_L.png') }
    }
    if ($case -eq 'no-count') { $result = 'VISUALQA_RESULT: OK' }
    if ($case -eq 'zero-count') { $result = 'VISUALQA_RESULT: OK rendered=0' }

    $mono = 'Cleanup mono', 'abort_threads: Failed aborting id 13'
    if ($case -eq 'mono-before') { @($mono) + $result | Set-Content -LiteralPath $LogFile; return 1 }
    $result | Set-Content -LiteralPath $LogFile
    if ($case -like 'd3d-*') {
        if ($case -ne 'd3d-other') { 'D3D12PipelineCacheLibrary::SaveCache' | Add-Content -LiteralPath $LogFile }
        return -1073741819
    }
    if ($case -like 'mono-*') {
        $mono | Add-Content -LiteralPath $LogFile
        if ($case -eq 'mono-crash') { 'Crash!!!' | Add-Content -LiteralPath $LogFile }
        return 1
    }
    if ($case -eq 'other-crash') { return 7 }
    return 0
}
'@ | Set-Content -LiteralPath (Join-Path $scripts 'env.ps1')
    . (Join-Path $scripts 'env.ps1')

    $cases = @(
        @{ Name = 'plain-complete'; Code = 0; Count = '2/2' }
        @{ Name = 'plain-stale'; Code = 1; Count = '1/2' }
        @{ Name = 'plain-mask'; Code = 1; Count = '1/2' }
        @{ Name = 'plain-envcube'; Code = 1; Count = '1/2' }
        @{ Name = 'plain-mirror'; Code = 1; Count = '1/2' }
        @{ Name = 'empty-file'; Code = 1; Count = '1/2' }
        @{ Name = 'no-count'; Code = 1; Message = 'missing or invalid rendered count' }
        @{ Name = 'zero-count'; Code = 1; Message = 'missing or invalid rendered count' }
        @{ Name = 'd3d-complete'; Code = 0; Count = '2/2'; Message = 'accepted' }
        @{ Name = 'd3d-stale'; Code = 1; Count = '1/2' }
        @{ Name = 'd3d-envcube'; Code = 1; Count = '1/2' }
        @{ Name = 'd3d-other'; Code = 1; Count = '2/2' }
        @{ Name = 'mono-complete'; Code = 0; Count = '2/2'; Message = 'accepted' }
        @{ Name = 'mono-stale'; Code = 1; Count = '1/2' }
        @{ Name = 'mono-envcube'; Code = 1; Count = '1/2' }
        @{ Name = 'mono-before'; Code = 1; Count = '2/2' }
        @{ Name = 'mono-crash'; Code = 1; Count = '2/2' }
        @{ Name = 'other-crash'; Code = 7; Count = '2/2' }
        @{ Name = 'matrix-complete'; Code = 0; Count = '9/9' }
        @{ Name = 'matrix-missing'; Code = 1; Count = '9/9'; Message = '7/9 matrix directories' }
    )
    $failures = foreach ($case in $cases) {
        $dest = Join-Path $fixture $case.Name
        if ($case.Name -like '*-stale') {
            New-Item -ItemType Directory -Path $dest | Out-Null
            $stale = Join-Path $dest 'cab-dash.png'
            Write-FakePng $stale
            (Get-Item -LiteralPath $stale).LastWriteTimeUtc = [datetime]::UtcNow.AddDays(-1)
        }
        $env:KAMION_QA_NAV_MATRIX = if ($case.Name -like 'matrix-*') { '1' } else { $null }
        $output = & pwsh -NoProfile -File "$scripts/visual-qa.ps1" -Scene DrivingLab -Tier High -Pc -OutputDir $dest 2>&1
        $code = $LASTEXITCODE
        $message = $output -join "`n"
        $summary = ($output | Where-Object { "$_" -match 'fresh main PNGs|invalid rendered count|accepted|visual-qa FAILED|\.png\s+\d+ KB' }) -join ' | '
        $summary = $summary.Replace($fixture, '<fixture>')
        Write-Host "$($case.Name) exit=$code | $summary"
        $count = $case['Count']
        if ($code -ne $case.Code -or ($count -and $message -notlike "*$count fresh main PNGs*") -or
            ($case.Message -and $message -notlike "*$($case.Message)*") -or
            ($case.Code -ne 0 -and $message -match 'frames; accepted')) {
            $case.Name
        }
    }
    if (-not $Observe -and $failures) { throw "Visual QA regressions failed: $($failures -join ', ')" }
    if (-not $Observe) { Write-Host "$($cases.Count)/$($cases.Count) Visual QA cases passed." }
} finally {
    $env:KAMION_QA_NAV_MATRIX = $originalMatrix
    $resolvedFixture = (Resolve-Path -LiteralPath $fixture).Path
    $resolvedScratch = (Resolve-Path -LiteralPath $scratch).Path
    if ((Split-Path -Parent $resolvedFixture) -ne $resolvedScratch -or
        (Split-Path -Leaf $resolvedFixture) -notmatch '^test-visual-qa-[0-9a-f]{32}$') {
        throw "Unexpected test directory: $resolvedFixture"
    }
    Remove-Item -LiteralPath $resolvedFixture -Recurse -Force
}
