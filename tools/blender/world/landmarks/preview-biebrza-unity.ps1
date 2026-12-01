$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
Push-Location $root
try {
    . ./scripts/env.ps1
    $job = 'codex-hero-biebrza-s25'
    $output = Join-Path $root "artifacts/$job"
    if (-not (Test-Path "$output/preview.glb")) { throw 'Run preview_biebrza.py first.' }
    $phone = 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'
    $sky = 'game/Assets/_Project/Rendering/Settings/Lighting/M_Sky.mat'
    $protected = @($sky, 'game/ProjectSettings/QualitySettings.asset', 'game/ProjectSettings/ProjectSettings.asset')
    if (git status --porcelain -- $protected) { throw 'Unity QA requires clean lighting and project settings.' }
    $dir = 'game/Assets/_Generated/BiebrzaPreviewTools/Editor'
    New-Item -ItemType Directory -Force $dir | Out-Null
    Copy-Item (Join-Path $PSScriptRoot 'BiebrzaPreview.cs') (Join-Path $dir 'BiebrzaPreview.cs') -Force
    pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $job
    if ($LASTEXITCODE -ne 0) { throw 'Unable to acquire the heavy slot.' }
    try {
        while (Test-Path $phone) { Start-Sleep -Seconds 60 }
        $code = Invoke-UnityBatch -LogFile "$output/unity.log" -BuildTarget Win64 -Arguments @(
            '-executeMethod', 'BiebrzaPreview.Run', '-materialTier', 'High', '-qaPcTiers', '1', '-qaNeighbours', 'none'
        )
        if ($code -ne 0 -or -not (Select-String -Quiet -Path "$output/unity.log" -Pattern 'BIEBRZA_QA_RESULT OK')) {
            Show-UnityLogErrors "$output/unity.log"
            throw "Biebrza visual QA failed. Unity exit $code."
        }
    } finally {
        git restore -- $protected
        pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $job
    }
} finally {
    Pop-Location
}
