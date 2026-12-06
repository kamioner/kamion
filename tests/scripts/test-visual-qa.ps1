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
function Write-FakePng($Path, [int]$Width, [int]$Height, [string]$Damage = '') {
    Add-Type -AssemblyName PresentationCore
    $bitmap = [Windows.Media.Imaging.BitmapSource]::Create(
        $Width, $Height, 96, 96, [Windows.Media.PixelFormats]::Gray8, $null,
        [byte[]]::new($Width * $Height), $Width)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new()
    try {
        $encoder.Save($stream)
        $png = $stream.ToArray()
    }
    finally { $stream.Dispose() }
    if ($Damage -eq 'header-only') { $png = $png[0..32] }
    if ($Damage -eq 'no-idat') { $png = $png[0..32] + $png[($png.Length - 12)..($png.Length - 1)] }
    if ($Damage -eq 'no-iend') { $png = $png[0..($png.Length - 13)] }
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
                    $damage = if ($case -eq 'matrix-corrupt' -and $size -eq '2560x1080' -and $light -eq 'night') { 'header-only' }
                    $id = if ($case -eq 'matrix-wrong-camera' -and $size -eq '2560x1080' -and $light -eq 'night') {
                        'cab-dash'
                    } else { 'cab-driver' }
                    $frameWidth, $frameHeight = $size.Split('x')
                    if ($case -eq 'matrix-wrong-size' -and $size -eq '2560x1080' -and $light -eq 'overcast') {
                        $frameWidth = 1920
                    }
                    Write-FakePng (Join-Path $variant "$id.png") $frameWidth $frameHeight $damage
                }
            }
        }
        if ($case -eq 'matrix-missing') {
            Write-FakePng (Join-Path $dest '1280x720-clear/cab-dash.png') 1280 720
        }
    } else {
        $width = $Arguments[[array]::IndexOf($Arguments, '-qaWidth') + 1]
        $height = $Arguments[[array]::IndexOf($Arguments, '-qaHeight') + 1]
        $driverWidth = $width
        $driverHeight = $height
        if ($case -in 'plain-clear-wrong-size', 'plain-overcast-wrong-size', 'd3d-wrong-width-complete', 'other-crash-wrong-size-complete') { $driverWidth = 1280 }
        if ($case -in 'plain-clear-wrong-size', 'plain-overcast-wrong-size', 'mono-wrong-height-complete') { $driverHeight = 720 }
        Write-FakePng (Join-Path $dest 'cab-driver.png') $driverWidth $driverHeight
        if ($case -like '*-complete' -or $case -in 'no-count', 'zero-count', 'other-crash', 'mono-before', 'mono-crash', 'd3d-other') {
            Write-FakePng (Join-Path $dest 'cab-dash.png') $width $height
        }
        if ($case -eq 'empty-file') { New-Item -ItemType File -Path (Join-Path $dest 'cab-dash.png') | Out-Null }
        if ($case -like '*-header-only') { Write-FakePng (Join-Path $dest 'cab-dash.png') $width $height 'header-only' }
        if ($case -eq 'plain-no-idat') { Write-FakePng (Join-Path $dest 'cab-dash.png') $width $height 'no-idat' }
        if ($case -eq 'plain-no-iend') { Write-FakePng (Join-Path $dest 'cab-dash.png') $width $height 'no-iend' }
        if ($case -eq 'plain-auxiliary-corrupt') {
            Write-FakePng (Join-Path $dest 'cab-dash.png') $width $height
            foreach ($auxiliary in 'cab-driver_mask.png', 'cab-driver_envcube.png', 'mirror_L.png', 'mirror_R.png') {
                Write-FakePng (Join-Path $dest $auxiliary) 1 1 'header-only'
            }
        }
        if ($case -like '*-envcube') { Write-FakePng (Join-Path $dest 'cab-driver_envcube.png') 1 1 }
        if ($case -eq 'plain-mask') { Write-FakePng (Join-Path $dest 'cab-driver_mask.png') 1 1 }
        if ($case -eq 'plain-mirror') { Write-FakePng (Join-Path $dest 'mirror_L.png') 1 1 }
        if ($case -in 'filter-wrong-camera', 'filter-ordinal') { Write-FakePng (Join-Path $dest 'cab-dash.png') $width $height }
        if ($case -like '*-filter-typo' -or $case -in 'plain-clear-wrong-size', 'plain-overcast-wrong-size') {
            $result = 'VISUALQA_RESULT: OK rendered=1'
        }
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
    if ($case -like 'other-crash*') { return 7 }
    return 0
}
'@ | Set-Content -LiteralPath (Join-Path $scripts 'env.ps1')
    . (Join-Path $scripts 'env.ps1')

    # C# compares normalized IDs ordinally. PowerShell's string operators ignore soft hyphens.
    $softHyphenId = "cab-da$([char]0x00ad)sh"
    $cases = @(
        @{ Name = 'plain-complete'; Code = 0; Count = '2/2' }
        @{ Name = 'plain-stale'; Code = 1; Count = '1/2' }
        @{ Name = 'plain-mask'; Code = 1; Count = '1/2' }
        @{ Name = 'plain-envcube'; Code = 1; Count = '1/2' }
        @{ Name = 'plain-mirror'; Code = 1; Count = '1/2' }
        @{ Name = 'empty-file'; Code = 1; Count = '1/2' }
        @{ Name = 'plain-header-only'; Code = 1; Count = '2/2'; Invalid = 'cab-dash.png' }
        @{ Name = 'plain-no-idat'; Code = 1; Count = '2/2'; Invalid = 'cab-dash.png' }
        @{ Name = 'plain-no-iend'; Code = 1; Count = '2/2'; Invalid = 'cab-dash.png' }
        @{ Name = 'plain-auxiliary-corrupt'; Code = 0; Count = '2/2' }
        @{ Name = 'no-count'; Code = 1; Message = 'missing or invalid rendered count' }
        @{ Name = 'zero-count'; Code = 1; Message = 'missing or invalid rendered count' }
        @{ Name = 'd3d-complete'; Code = 0; Count = '2/2'; Message = 'accepted' }
        @{ Name = 'd3d-header-only'; Code = 1; Count = '2/2'; Invalid = 'cab-dash.png' }
        @{ Name = 'd3d-stale'; Code = 1; Count = '1/2' }
        @{ Name = 'd3d-envcube'; Code = 1; Count = '1/2' }
        @{ Name = 'd3d-other'; Code = 1; Count = '2/2' }
        @{ Name = 'mono-complete'; Code = 0; Count = '2/2'; Message = 'accepted' }
        @{ Name = 'mono-header-only'; Code = 1; Count = '2/2'; Invalid = 'cab-dash.png' }
        @{ Name = 'mono-stale'; Code = 1; Count = '1/2' }
        @{ Name = 'mono-envcube'; Code = 1; Count = '1/2' }
        @{ Name = 'mono-before'; Code = 1; Count = '2/2' }
        @{ Name = 'mono-crash'; Code = 1; Count = '2/2' }
        @{ Name = 'other-crash'; Code = 7; Count = '2/2' }
        @{ Name = 'matrix-complete'; Code = 0; Count = '9/9' }
        @{ Name = 'matrix-missing'; Code = 1; Count = '9/9'; Message = '7/9 matrix directories' }
        @{ Name = 'matrix-corrupt'; Code = 1; Count = '9/9'; Invalid = '2560x1080-night/cab-driver.png' }
        @{ Name = 'filter-complete'; Code = 0; Count = '2/2'; Cameras = 'CAB_DRIVER,cab-dash,CAB_DASH'; Lighting = 'clear' }
        @{ Name = 'plain-filter-typo'; Code = 1; Count = '1/1'; Cameras = 'cab-driver,cab-dahs'; Missing = 'cab-dahs'; Lighting = 'overcast' }
        @{ Name = 'filter-wrong-camera'; Code = 1; Count = '2/2'; Cameras = 'cab-driver,cab-mirror-front'; Missing = 'cab-mirror-front' }
        @{ Name = 'filter-ordinal'; Code = 1; Count = '2/2'; Cameras = "cab-driver,$softHyphenId"; Missing = $softHyphenId }
        @{ Name = 'filter-stale'; Code = 1; Count = '1/2'; Cameras = 'cab-driver,cab-dash'; Missing = 'cab-dash' }
        @{ Name = 'filter-header-only'; Code = 1; Count = '2/2'; Cameras = 'cab-driver,cab-dash'; Missing = 'cab-dash'; Invalid = 'cab-dash.png' }
        @{ Name = 'd3d-filter-complete'; Code = 0; Count = '2/2'; Cameras = 'cab-driver,cab-dash'; Message = 'accepted' }
        @{ Name = 'd3d-filter-typo'; Code = 1; Count = '1/1'; Cameras = 'cab-driver,cab-dahs'; Missing = 'cab-dahs' }
        @{ Name = 'mono-filter-complete'; Code = 0; Count = '2/2'; Cameras = 'cab-driver,cab-dash'; Message = 'accepted' }
        @{ Name = 'mono-filter-typo'; Code = 1; Count = '1/1'; Cameras = 'cab-driver,cab-dahs'; Missing = 'cab-dahs' }
        @{ Name = 'matrix-filter-complete'; Code = 0; Count = '9/9'; Cameras = 'CAB_DRIVER' }
        @{ Name = 'matrix-wrong-camera'; Code = 1; Count = '9/9'; Cameras = 'CAB_DRIVER'; Missing = 'CAB_DRIVER'; MissingDir = '2560x1080-night' }
        @{ Name = 'plain-overcast-complete'; Code = 0; Count = '2/2'; Lighting = 'overcast'; Cameras = 'cab-driver' }
        @{ Name = 'plain-clear-wrong-size'; Code = 1; Count = '1/1'; Lighting = 'clear'; Cameras = 'cab-driver'; Invalid = 'cab-driver.png'; SizeError = 'expected 1920x1080, got 1280x720' }
        @{ Name = 'plain-overcast-wrong-size'; Code = 1; Count = '1/1'; Lighting = 'overcast'; Cameras = 'cab-driver'; Invalid = 'cab-driver.png'; SizeError = 'expected 1920x1080, got 1280x720' }
        @{ Name = 'd3d-wrong-width-complete'; Code = 1; Count = '2/2'; Invalid = 'cab-driver.png'; SizeError = 'expected 1920x1080, got 1280x1080' }
        @{ Name = 'mono-wrong-height-complete'; Code = 1; Count = '2/2'; Invalid = 'cab-driver.png'; SizeError = 'expected 1920x1080, got 1920x720' }
        @{ Name = 'other-crash-wrong-size-complete'; Code = 1; Count = '2/2'; Invalid = 'cab-driver.png'; SizeError = 'expected 1920x1080, got 1280x1080'; Message = 'Unity exit 7' }
        @{ Name = 'matrix-wrong-size'; Code = 1; Count = '9/9'; Invalid = '2560x1080-overcast/cab-driver.png'; SizeError = 'expected 2560x1080, got 1920x1080' }
    )
    $failures = foreach ($case in $cases) {
        $dest = Join-Path $fixture $case.Name
        if ($case.Name -like '*-stale') {
            New-Item -ItemType Directory -Path $dest | Out-Null
            $stale = Join-Path $dest 'cab-dash.png'
            Write-FakePng $stale 1920 1080
            (Get-Item -LiteralPath $stale).LastWriteTimeUtc = [datetime]::UtcNow.AddDays(-1)
        }
        $env:KAMION_QA_NAV_MATRIX = if ($case.Name -like 'matrix-*') { '1' } else { $null }
        $options = @()
        if ($case.Cameras) { $options += @('-Cameras', $case.Cameras) }
        if ($case.Lighting) { $options += @('-Lighting', $case.Lighting) }
        $output = & pwsh -NoProfile -File "$scripts/visual-qa.ps1" -Scene DrivingLab -Tier High -Pc -Width 1920 -Height 1080 -OutputDir $dest @options 2>&1
        $code = $LASTEXITCODE
        $message = $output -join "`n"
        $summary = ($output | Where-Object { "$_" -match 'fresh main PNGs|invalid rendered count|invalid PNG|missing requested camera|accepted|visual-qa FAILED|\.png\s+\d+ KB' }) -join ' | '
        $summary = $summary.Replace($fixture, '<fixture>')
        Write-Host "$($case.Name) exit=$code | $summary"
        $count = $case['Count']
        $invalid = if ($case.Invalid) { [IO.Path]::GetFullPath((Join-Path $dest $case.Invalid)) }
        $missingDir = if ($case.MissingDir) { Join-Path $dest $case.MissingDir } else { $dest }
        if ($code -ne $case.Code -or ($count -and $message -notlike "*$count fresh main PNGs*") -or
            ($case.Message -and $message -notlike "*$($case.Message)*") -or
            ($invalid -and -not $message.Contains("invalid PNG '${invalid}'")) -or
            ($case.SizeError -and -not $message.Contains("invalid PNG '${invalid}': $($case.SizeError)")) -or
            ($case.Missing -and -not $message.Contains("missing requested camera IDs in '${missingDir}': '$($case.Missing)'")) -or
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
