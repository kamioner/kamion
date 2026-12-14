$ErrorActionPreference = 'Stop'
$owner = 'codex-swiat-runtime-s25'
$out = "$PWD/artifacts/$owner"
$phone = 'C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN'
while (Test-Path $phone) { Start-Sleep -Seconds 60 }
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'slot' }
try {
    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py *> "$out/tests.log"
    Get-Content "$out/tests.log" -Tail 4
    if (Test-Path $phone) { throw 'PHONE_RUN' }
    & 'C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Unity.exe' -batchmode -quit -projectPath "$PWD/game" -buildTarget Win64 -executeMethod TileLab.LabBuild.Build -logFile "$out/build.log" | Out-Host
    if ($LASTEXITCODE) { Get-Content "$out/build.log" -Tail 18; throw 'Unity' }
    foreach ($mode in @("before","after")) {
        if (Test-Path $phone) { throw "PHONE_RUN" }
        & "$out/lab/Probe.exe" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -tileLab "$out" $mode -logFile "$out/$mode.log" | Out-Host
        if ($LASTEXITCODE) { Get-Content "$out/$mode.log" -Tail 18; throw $mode }
        Get-Content "$out/$mode.txt"
    }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}

