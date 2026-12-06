<#
.SYNOPSIS
  Render the visual-QA control cameras of a scene to PNG (Unity batchmode, needs a GPU).
.EXAMPLE
  pwsh scripts/visual-qa.ps1 -Scene Boot
  pwsh scripts/visual-qa.ps1 -Scene Boot -Width 1920 -Height 1080 -Tier High
  pwsh scripts/visual-qa.ps1 -Scene WorldC -Tier Low -Lighting overcast -OutputDir artifacts/visual-qa/WorldC/Low-overcast
  pwsh scripts/visual-qa.ps1 -Scene WorldC -Tier Ultra -Pc -Width 1920 -Height 1080   # PC tier (ADR 0269)
.NOTES
  Output: artifacts/visual-qa/<Scene>/<camera-id>.png. Rendering does not work with -nographics,
  so Unity runs batchmode with the GPU. Look at every PNG yourself (skill visual-qa).
  Includes SHA-256 manifests for imported world materials when any are present.
#>
param(
    [string]$Scene = 'Boot',
    [int]$Width = 2340,
    [int]$Height = 1080,
    [ValidateSet('Low', 'Medium', 'High', 'Ultra')] [string]$Tier = 'Medium',
    [string]$OutputDir,
    [ValidateSet('', 'clear', 'overcast', 'lowsun', 'dusk', 'night')] [string]$Lighting = '',
    # Comma-separated camera IDs. Every requested camera must yield a fresh, readable main PNG of the expected size.
    [string]$Cameras = '',
    [ValidateSet('', 'on', 'off')] [string]$WideGlass = '',
    # Optional CPU-estimate detail for one camera; writes one TSV row per visible submesh.
    [string]$StatsDetailCamera = '',
    [string]$StatsDetailPath = '',
    # ADR 0175 evidence: force truck lamp groups on, e.g. 'rearfog,hazard,low'.
    [string]$TruckLamps = '',
    # A7 before/after: 'off' renders without the cab fill and the cab-view lift (CabInteriorLighting).
    [ValidateSet('on', 'off')] [string]$CabFill = 'on',
    # ADR 0044 r9 A/B: 'none' renders the cab with the state the phone had before r9 (no view camera -> exterior cab state).
    [ValidateSet('explicit', 'none')] [string]$CabView = 'explicit',
    # Ablation overrides (RenderOverrides keys), e.g. 'rq_hlod=0,rq_trees=0'.
    [string]$Rq = '',
    # ADR 0043 option (c) owner A/B: phone-style white-balance adaptation strength 0..1 ('' = preset value, 0).
    [string]$WbAdapt = '',
    # ADR 0043 diagnostic: hide the glazing.
    [switch]$NoGlass,
    # Editor GPU timing: N extra renders per camera (stats.txt, VISUALQA_TIMING lines in the log).
    [int]$TimeFrames = 0,
    # Render scale override (e.g. 0.80 = ADR 0046 adaptive floor); default = the tier's.
    [string]$RenderScale = '',
    # REVIEW r6 W-P0 measurement: power-line conductors on (default), off, or solid (full opacity, black).
    [ValidateSet('on', 'off', 'solid')] [string]$Wires = 'on',
    # Adds the Stage 3 gate cameras (e.g. Data/Regions/<region>/gate3_cameras.json) to the scene's control cameras.
    [string]$Gate3 = '',
    # Parapet run-off A/B: off renders hall walls without the _RUNOFF streak layer.
    [ValidateSet('on', 'off')] [string]$Runoff = 'on',
    # Measurement mask: '<renderer>[:<slot>][;...]' also writes <id>_mask.png with those slots flat magenta.
    [string]$Mask = '',
    # ADR 0056: also write <id>_envcube.png (the vehicle reflection cube of that frame, 6 faces).
    [switch]$EnvDump,
    # Unity -buildTarget of the batch run (Windows primary, ADR 0261): Win64 avoids a platform switch after
    # import-region.ps1 -BuildTarget Win64 in the same checkout.
    [ValidateSet('Android', 'Win64')] [string]$BuildTarget = 'Android',
    # ADR 0269 (pc-visual-s23): render the PC tier (URP_PC_<Tier>, PcGraphicsTiers values) instead of the mobile tier.
    [switch]$Pc,
    # Diagnostic A/B: QualitySettings.anisotropicFiltering for this render (0 Disable, 1 Enable, 2 ForceEnable).
    [ValidateSet('', '0', '1', '2')] [string]$Aniso = '',
    # D84 cab-view-s24: move the truck + trailer to region-local E,N with a compass heading (e.g. a roundabout ring)
    [string]$TruckPose = '',
    # DrivingLab: preview a detached trailer resting on its landing gear.
    [switch]$ParkedTrailer,
    # D84 cab-view-s24: TSV of mirror heads / windscreen top edge vs the cab-view frames (Editor/VisualQA/CabViewQa.cs)
    [string]$CabViewAudit = '',
    # Steering handwheel angle in degrees (+ = clockwise / right turn, matching VehicleVisuals.LateUpdate).
    [string]$SteerDeg = '',
    # Normalised parked -> outbound -> return -> parked wiper cycle (ADR 0355).
    [ValidateRange(0, 1)] [double]$WiperPhase = 0,
    # world-edge-s24 (ADR 0353): real neighbour tiles behind the closed seams. 'auto' (default) = edge neighbours on the
    # sides where the tile closes a road (skipped if not imported in this tier); 'none' = tile alone (closure QA);
    # or a comma list of graph neighbours (strict: must be imported).
    [string]$Neighbours = 'auto'
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/env.ps1"
. "$PSScriptRoot/visual-qa-materials.ps1"

function Get-VisualQaPngSize([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    try {
        # The Windows decoder can return pixels from a prefix of a PNG. Require the complete IEND chunk as well.
        $endChunk = [byte[]]::new(12)
        $stream.Position = $stream.Length - $endChunk.Length
        $stream.ReadExactly($endChunk, 0, $endChunk.Length)
        if ([Convert]::ToHexString($endChunk) -cne '0000000049454E44AE426082') {
            throw 'Missing complete PNG IEND chunk.'
        }

        $stream.Position = 0
        $decoder = [Windows.Media.Imaging.PngBitmapDecoder]::new($stream, 'None', 'OnDemand')
        $frame = $decoder.Frames[0]
        $stride = [int][Math]::Ceiling($frame.PixelWidth * $frame.Format.BitsPerPixel / 8.0)
        $pixels = [byte[]]::new($stride * $frame.PixelHeight)
        $frame.CopyPixels($pixels, $stride, 0)
        return "$($frame.PixelWidth)x$($frame.PixelHeight)"
    }
    finally {
        $stream.Dispose()
    }
}

if (-not $OutputDir) { $OutputDir = Join-Path $ArtifactsDir "visual-qa/$Scene" }
$OutputDir = [IO.Path]::GetFullPath($OutputDir, (Get-Location).Path)
$log = Join-Path $LogsDir "visual-qa-$Scene-$(Get-Timestamp).log"
$qaArgs = @(
    '-executeMethod', 'Game.Editor.VisualQA.VisualQaRunner.RenderControlCameras',
    '-qaScene', $Scene, '-qaWidth', $Width, '-qaHeight', $Height, '-qaTier', $Tier, '-qaOutput', $OutputDir)
if ($Lighting) { $qaArgs += @('-qaLighting', $Lighting) }
if ($Cameras) { $qaArgs += @('-qaCameras', $Cameras) }
if ($WideGlass) { $qaArgs += @('-qaWideGlass', $WideGlass) }
if ([bool]$StatsDetailCamera -ne [bool]$StatsDetailPath) { throw 'Specify both -StatsDetailCamera and -StatsDetailPath.' }
if ($StatsDetailCamera) { $qaArgs += @('-qaStatsDetailCamera', $StatsDetailCamera, '-qaStatsDetailPath', [IO.Path]::GetFullPath($StatsDetailPath, (Get-Location).Path)) }
if ($TruckLamps) { $qaArgs += @('-qaTruckLamps', $TruckLamps) }
if ($WbAdapt) { $qaArgs += @('-qaWbAdapt', $WbAdapt) }
if ($NoGlass) { $qaArgs += @('-qaNoGlass', '1') }
if ($CabFill -eq 'off') { $qaArgs += @('-qaCabFill', 'off') }
if ($CabView -ne 'explicit') { $qaArgs += @('-qaCabView', $CabView) }
if ($Rq) { $qaArgs += @('-qaRq', $Rq) }
if ($RenderScale) { $qaArgs += @('-qaRenderScale', $RenderScale) }
if ($Wires -ne 'on') { $qaArgs += @('-qaWires', $Wires) }
if ($Runoff -ne 'on') { $qaArgs += @('-qaRunoff', $Runoff) }
if ($Gate3) { $qaArgs += @('-qaGate3', [IO.Path]::GetFullPath($Gate3, (Get-Location).Path)) }
if ($TimeFrames -gt 0) { $qaArgs += @('-qaTimeFrames', $TimeFrames) }
if ($Mask) { $qaArgs += @('-qaMask', $Mask) }
if ($EnvDump) { $qaArgs += @('-qaEnvDump', '1') }
if ($Pc) { $qaArgs += @('-qaPcTiers', '1') }
if ($Aniso) { $qaArgs += @('-qaAniso', $Aniso) }
if ($TruckPose) { $qaArgs += @('-qaTruckPose', $TruckPose) }
if ($ParkedTrailer) { $qaArgs += @('-qaParkedTrailer', '1') }
if ($CabViewAudit) { $qaArgs += @('-qaCabViewAudit', [IO.Path]::GetFullPath($CabViewAudit, (Get-Location).Path)) }
if ($SteerDeg -ne '') { $qaArgs += @('-qaSteerDeg', $SteerDeg) }
if ($PSBoundParameters.ContainsKey('WiperPhase')) { $qaArgs += @('-qaWiperPhase', $WiperPhase.ToString([cultureinfo]::InvariantCulture)) }
if ($Neighbours -ne 'auto') { $qaArgs += @('-qaNeighbours', $(if ($Neighbours) { $Neighbours } else { 'none' })) }
$worldDirectory = Join-Path $ProjectPath 'Assets/_Generated/World'
$materialsBefore = @(Get-VisualQaMaterialHashes $worldDirectory)
$runStart = [datetime]::UtcNow
try {
    $code = Invoke-UnityBatch -LogFile $log -Arguments $qaArgs -BuildTarget $BuildTarget
}
finally {
    $materialsAfter = @(Get-VisualQaMaterialHashes $worldDirectory)
    Assert-VisualQaMaterialHashes $materialsBefore $materialsAfter $OutputDir
}

$result = Select-String -LiteralPath $log -Pattern 'VISUALQA_RESULT:.*' | Select-Object -Last 1

$expected = 0
$hasRenderCount = $result -and $result.Line -cmatch 'VISUALQA_RESULT: OK rendered=([0-9]+)(?:\s|$)' -and
    [int]::TryParse($Matches[1], [ref]$expected) -and $expected -gt 0
$framesComplete = $false
$wrongFrameSize = $false
if (-not $hasRenderCount -and $result -and $result.Line -match 'VISUALQA_RESULT: OK') {
    Write-Host 'visual-qa: missing or invalid rendered count in VISUALQA_RESULT.' -ForegroundColor Red
}
if ($hasRenderCount -or $Cameras) {
    $frameSizes = [ordered]@{}
    if ($env:KAMION_QA_NAV_MATRIX -eq '1') {
        # The runner writes one camera PNG per resolution/weather pair in navigation matrix mode.
        foreach ($size in '1280x720', '1920x1080', '2560x1080') {
            foreach ($light in 'clear', 'overcast', 'night') {
                $frameSizes[(Join-Path $OutputDir "$size-$light")] = $size
            }
        }
    }
    else {
        $frameSizes[[IO.Path]::TrimEndingDirectorySeparator($OutputDir)] = "${Width}x${Height}"
    }
    $frameDirs = @($frameSizes.Keys)
    $freshFrames = @(Get-ChildItem -LiteralPath $frameDirs -File -Filter '*.png' -ErrorAction SilentlyContinue |
        Where-Object {
            $_.LastWriteTimeUtc -ge $runStart -and $_.Length -gt 0 -and
                $_.Name -notmatch '(_mask|_envcube)\.png$|^mirror_[LR]\.png$'
        })
    if ($hasRenderCount) {
        $framesComplete = $freshFrames.Count -eq $expected
        $frameSummary = "visual-qa: saved $($freshFrames.Count)/$expected fresh main PNGs in $OutputDir"
        if ($env:KAMION_QA_NAV_MATRIX -eq '1') {
            $singleFrameDirs = @($freshFrames | Group-Object DirectoryName | Where-Object Count -eq 1).Count
            $framesComplete = $framesComplete -and $singleFrameDirs -eq $frameDirs.Count
            $frameSummary += " ($singleFrameDirs/$($frameDirs.Count) matrix directories with one frame)"
        }
        Write-Host $frameSummary
    }
    $readableFrames = @()
    if ($freshFrames.Count -gt 0) {
        Add-Type -AssemblyName PresentationCore
        $readableFrames = @(foreach ($frame in $freshFrames) {
            try {
                $actualSize = Get-VisualQaPngSize $frame.FullName
            }
            catch {
                Write-Host "visual-qa: invalid PNG '$($frame.FullName)': $($_.Exception.GetBaseException().Message)" -ForegroundColor Red
                $framesComplete = $false
                continue
            }
            $expectedSize = $frameSizes[$frame.DirectoryName]
            if ($actualSize -cne $expectedSize) {
                Write-Host "visual-qa: invalid PNG '$($frame.FullName)': expected $expectedSize, got $actualSize" -ForegroundColor Red
                $wrongFrameSize = $true
                $framesComplete = $false
            }
            $frame
        })
    }
    if ($Cameras) {
        # Match Gate3Cameras.Norm on both the requested IDs and the runner's file names.
        $requestedIds = $Cameras.Split(',')
        foreach ($dir in $frameDirs) {
            $directory = [IO.Path]::TrimEndingDirectorySeparator($dir)
            $savedIds = @($readableFrames | Where-Object DirectoryName -eq $directory |
                ForEach-Object { $_.BaseName.Replace('_', '-').ToLowerInvariant() })
            $missingIds = @($requestedIds | Where-Object {
                [Array]::IndexOf($savedIds, $_.Replace('_', '-').ToLowerInvariant()) -lt 0
            })
            if ($missingIds.Count -gt 0) {
                Write-Host "visual-qa: missing requested camera IDs in '${dir}': '$($missingIds -join "', '")'" -ForegroundColor Red
                $framesComplete = $false
            }
        }
    }
}

# ADR 0051: Unity 6000.3.28f1 sporadically access-violates (0xC0000005 = -1073741819) AFTER the runner finished, inside
# EditorApplication.Exit -> DestroyGfxDevice -> ~D3D12PipelineCache -> D3D12PipelineCacheLibrary::SaveCache (engine bug,
# no managed/our resources on the stack). Accept the run only when ALL of this is proven: exit code is exactly that
# access violation, the crash stack contains the known signature, and the declared frames are complete.
if ($code -eq -1073741819 -and $framesComplete) {
    if (Select-String -LiteralPath $log -SimpleMatch 'D3D12PipelineCacheLibrary::SaveCache' -Quiet) {
        Write-Warning "Unity crashed on shutdown (0xC0000005 in D3D12PipelineCacheLibrary::SaveCache, known engine bug, ADR 0051) AFTER writing all $expected frames; accepted."
        $code = 0
    }
    else { Write-Host 'shutdown crash NOT accepted: missing D3D12PipelineCacheLibrary::SaveCache signature.' -ForegroundColor Red }
}
# ADR 0083: second shutdown flake of 6000.3.28f1 (2 of 18 runs in truck-ext-r10): the runner finished, every frame is on
# disk, the editor reaches "Cleanup mono", then "abort_threads: Failed aborting id ..." and the process ends with a
# non-zero code and NO crash stack (the log just stops after "debugger-agent: Unable to listen"). Accept only when all of
# it is proven: VISUALQA_RESULT: OK rendered=N, N fresh readable PNGs of the expected size, "Cleanup mono" and the abort_threads line AFTER the result
# line, and no crash marker anywhere in the log. Anything else stays a failure.
if ($code -ne 0 -and $framesComplete) {
    $after = $result.LineNumber
    $mono = Select-String -Path $log -SimpleMatch 'Cleanup mono' | Where-Object { $_.LineNumber -gt $after } | Select-Object -First 1
    $abort = Select-String -Path $log -SimpleMatch 'abort_threads: Failed aborting' | Where-Object { $_.LineNumber -gt $after } | Select-Object -First 1
    $crash = Select-String -Path $log -Pattern 'Crash!!!|Obtained \d+ stack frames|Fatal Error|error CS\d+' -Quiet
    if ($mono -and $abort -and -not $crash) {
        Write-Warning "Unity exited with code $code during mono cleanup (abort_threads, no crash stack) AFTER writing all $expected frames; accepted (ADR 0083)."
        $code = 0
    }
}
if ($code -ne 0 -or -not $framesComplete) {
    Write-Host "visual-qa FAILED (Unity exit $code), log: $log" -ForegroundColor Red
    Show-UnityLogErrors $log
    if ($wrongFrameSize) { exit 1 }
    exit ([Math]::Max(1, $code))
}
Write-Host $result.Line
$freshFrames | ForEach-Object { Write-Host ("  {0}  {1:N0} KB" -f $_.FullName, ($_.Length / 1KB)) }
Write-Host "log: $log"
exit 0
