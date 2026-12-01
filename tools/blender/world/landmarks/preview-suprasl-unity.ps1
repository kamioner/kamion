$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
Push-Location $root
try {
    . ./scripts/env.ps1
    $job = 'codex-hero-suprasl-s25'
    $output = Join-Path $root "artifacts/$job"
    if (-not (Test-Path "$output/preview.glb") -or -not (Test-Path "$output/gis-placement.json") -or
        -not (Test-Path "$output/preview-materials.json")) {
        throw 'Run preview_suprasl.py first.'
    }
    $dir = 'game/Assets/_Generated/GrajewoPreviewTools/Editor'
    New-Item -ItemType Directory -Force $dir | Out-Null
    Copy-Item (Join-Path $PSScriptRoot 'GrajewoPreview.cs') (Join-Path $dir 'GrajewoPreview.cs') -Force
    pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $job
    if ($LASTEXITCODE -ne 0) { throw 'Unable to acquire the heavy slot.' }
    try {
        while (Test-Path "C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN") { Start-Sleep -Seconds 60 }
        $code = Invoke-UnityBatch -LogFile "$output/unity.log" -BuildTarget Win64 -Arguments @(
            '-executeMethod', 'GrajewoPreview.RunSuprasl', '-materialTier', 'High', '-qaPcTiers', '1',
            '-qaNeighbours', 'none'
        )
        if ($code -ne 0 -or -not (Select-String -Quiet -Path "$output/unity.log" -Pattern 'SUPRASL_QA_RESULT OK')) {
            Show-UnityLogErrors "$output/unity.log"
            throw "Suprasl visual QA failed. Unity exit $code."
        }
    } finally {
        pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $job
    }
} finally {
    Pop-Location
}
