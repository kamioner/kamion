$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
Push-Location $root
try {
    . ./scripts/env.ps1
    $job = 'codex-hero-goniadz-s25'
    $output = Join-Path $root "artifacts/$job"
    if (-not (Test-Path "$output/preview.glb") -or -not (Test-Path "$output/gis-placement.json")) {
        throw 'Run preview_goniadz.py first.'
    }
    $phone = 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'
    $protected = @('game/Assets/_Project/Rendering/Settings/Lighting/M_Sky.mat',
        'game/ProjectSettings/QualitySettings.asset', 'game/ProjectSettings/ProjectSettings.asset')
    if (git status --porcelain -- $protected) { throw 'Unity QA requires clean lighting and project settings.' }
    pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $job
    if ($LASTEXITCODE -ne 0) { throw 'Unable to acquire the heavy slot.' }
    try {
        while (Test-Path $phone) { Start-Sleep -Seconds 60 }
        $dir = 'game/Assets/_Generated/GoniadzPreviewTools/Editor'
        New-Item -ItemType Directory -Force $dir | Out-Null
        Copy-Item (Join-Path $PSScriptRoot 'GrajewoPreview.cs') (Join-Path $dir 'GrajewoPreview.cs') -Force
        $code = Invoke-UnityBatch -LogFile "$output/unity.log" -BuildTarget Win64 -Arguments @(
            '-executeMethod', 'GrajewoPreview.RunGoniadz', '-materialTier', 'High', '-qaPcTiers', '1', '-qaNeighbours', 'none'
        )
        if ($code -ne 0 -or -not (Select-String -Quiet -Path "$output/unity.log" -Pattern 'GONIADZ_QA_RESULT OK')) {
            Show-UnityLogErrors "$output/unity.log"
            throw "Goniadz visual QA failed. Unity exit $code."
        }
        while (Test-Path $phone) { Start-Sleep -Seconds 60 }
        $code = Invoke-UnityBatch -LogFile "$output/editmode.log" -BuildTarget Win64 -NoQuit -NoGraphics -Arguments @(
            '-runTests', '-testPlatform', 'EditMode', '-testFilter', 'Game.Tests.HeroLandmarkImportTests',
            '-testResults', "$output/editmode.xml"
        )
        if ($code -ne 0) {
            Show-UnityLogErrors "$output/editmode.log"
            throw "Goniadz EditMode failed. Unity exit $code."
        }
        [xml]$results = Get-Content "$output/editmode.xml" -Raw
        if ([int]$results.'test-run'.passed -ne 1) { throw 'Expected one passed importer test.' }
    } finally {
        git restore -- $protected
        pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $job
    }
} finally {
    Pop-Location
}
