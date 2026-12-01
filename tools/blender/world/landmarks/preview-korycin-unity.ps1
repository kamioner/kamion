$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
Push-Location $root
try {
    . ./scripts/env.ps1
    $job = 'codex-hero-korycin-s25'
    $output = Join-Path $root "artifacts/$job"
    if (-not (Test-Path "$output/preview.glb") -or -not (Test-Path "$output/gis-placement.json")) {
        throw 'Run preview_korycin.py first.'
    }
    $phone = 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'
    $sky = 'game/Assets/_Project/Rendering/Settings/Lighting/M_Sky.mat'
    $protected = @($sky, 'game/ProjectSettings/QualitySettings.asset', 'game/ProjectSettings/ProjectSettings.asset')
    if (git status --porcelain -- $protected) { throw 'Unity QA requires clean lighting and project settings.' }
    pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $job
    if ($LASTEXITCODE -ne 0) { throw 'Unable to acquire the heavy slot.' }
    try {
        while (Test-Path $phone) { Start-Sleep -Seconds 60 }
        $dir = 'game/Assets/_Generated/GrajewoPreviewTools/Editor'
        New-Item -ItemType Directory -Force $dir | Out-Null
        Copy-Item (Join-Path $PSScriptRoot 'GrajewoPreview.cs') (Join-Path $dir 'GrajewoPreview.cs') -Force
        $code = Invoke-UnityBatch -LogFile "$output/unity.log" -BuildTarget Win64 -Arguments @(
            '-executeMethod', 'GrajewoPreview.RunKorycin', '-materialTier', 'High', '-qaPcTiers', '1', '-qaNeighbours', 'none'
        )
        if ($code -ne 0 -or -not (Select-String -Quiet -Path "$output/unity.log" -Pattern 'KORYCIN_QA_RESULT OK')) {
            Show-UnityLogErrors "$output/unity.log"
            throw "Korycin visual QA failed. Unity exit $code."
        }
    } finally {
        git restore -- $protected
        pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $job
    }
} finally {
    Pop-Location
}

