# Uruchomić po #12 i fali 20 z katalogu repozytorium lidera.
param(
    [Parameter(Mandatory)] [string]$Exe,
    [string]$OutputDir = 'artifacts/codex-b093-tint-s25/unity-ab'
)
$ErrorActionPreference = 'Stop'
$exePath = (Resolve-Path -LiteralPath $Exe).Path
$owner = 'codex-b093-tint-s25-odbior'
$lock = 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'

function Wait-PhoneRun {
    while (Test-Path -LiteralPath $lock) { Start-Sleep -Seconds 60 }
}

pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE -ne 0) { throw 'Brak slotu heavy' }
try {
    Wait-PhoneRun
    . ./scripts/env.ps1
    $outputPath = (New-Item -ItemType Directory -Force $OutputDir).FullName
    $probeLog = Join-Path $outputPath 'tint-probe.log'
    $probeJson = Join-Path $outputPath 'tint-probe.json'
    $probeExit = Invoke-UnityBatch -BuildTarget Win64 -LogFile $probeLog -Arguments @(
        '-force-d3d11', '-executeMethod', 'Game.Editor.VisualQA.WorldPbrTintProbe.RunBatch', '-tintProbeOutput', $probeJson
    )
    if ($probeExit -ne 0) { throw "Sonda tint: $probeLog" }

    foreach ($target in @(
        @{ Scene = 'WorldC_High'; Cameras = 'stretch-05-docks'; Id = 'C' },
        @{ Scene = 'World_bialystok-dojlidy_High'; Cameras = 'photo-P11-094,photo-P11-001'; Id = 'Dojlidy' }
    )) {
        $qa = @{
            Scene = $target.Scene; Cameras = $target.Cameras; BuildTarget = 'Win64'; Pc = $true
            Tier = 'High'; Width = 1920; Height = 1080; Neighbours = 'none'
        }
        foreach ($weather in 'clear','overcast') {
            $prefix = Join-Path $OutputDir "$($target.Id)-$weather"
            # Keep vegetation alpha-to-coverage disabled in both MSAA samples.
            $variants = [ordered]@{
                baseline = @{ Rq = ''; Runoff = 'on' }
                'dither-off' = @{ Rq = 'rq_dither=0'; Runoff = 'on' }
                'msaa-4' = @{ Rq = 'rq_msaa=4,rq_a2c=0'; Runoff = 'on' }
                'msaa-1' = @{ Rq = 'rq_msaa=1,rq_a2c=0'; Runoff = 'on' }
                'shadow-off' = @{ Rq = 'rq_shadow=0'; Runoff = 'on' }
                'normal-bias-1' = @{ Rq = 'rq_shadownormal=1'; Runoff = 'on' }
                'runoff-off' = @{ Rq = ''; Runoff = 'off' }
            }
            foreach ($variant in $variants.GetEnumerator()) {
                Wait-PhoneRun
                $ab = $variant.Value
                & scripts/visual-qa.ps1 @qa @ab -Lighting $weather -OutputDir "$prefix/$($variant.Key)"
                if ($LASTEXITCODE -ne 0) { throw "Render: $prefix/$($variant.Key)" }
            }
        }
    }

    foreach ($weather in 'clear','overcast') {
        foreach ($sharpness in '0','0.75') {
            Wait-PhoneRun
            $extra = @('-force-d3d11','-qacam','stretch-05-docks','-lighting',$weather,
                       '-rq_scale','0.8','-rq_upscale','fsr','-rq_msaa','4','-rq_dither','0',
                       '-rq_skydither','0','-rq_fsrsharp',$sharpness)
            $log = Join-Path $OutputDir "RCAS-$weather-$sharpness.txt"
            & scripts/build-windows.ps1 -SkipBuild -Run -Exe $exePath -Scene bialystok-industrial-c `
                -Tier High -Width 1920 -Height 1080 -Fps 60 -RunSeconds 15 -ShotSeconds 10 `
                -NoSysload -ExtraPlayerArgs $extra 2>&1 | Tee-Object -FilePath $log
            if ($LASTEXITCODE -ne 0) { throw "Player RCAS: $weather/$sharpness" }
        }
    }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
