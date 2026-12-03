param([string]$ResumeFarField)

$ErrorActionPreference = 'Stop'
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$owner = 'codex-b039-determinism-s25'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { exit $LASTEXITCODE }
try {
    $matrixArgs = @("$PSScriptRoot/matrix.py", '--wgpy', $wgpy, '--out', "$PSScriptRoot/matrix")
    if ($ResumeFarField) { $matrixArgs += @('--resume-far-field', $ResumeFarField) }
    cmd /d /c $wgpy @matrixArgs
    $matrixExit = $LASTEXITCODE
    cmd /d /c $wgpy -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_unit_determinism.py tools/worldgen/tests/test_determinism_0173.py 2>&1 | Tee-Object -FilePath "$PSScriptRoot/pytest.log"
    $testExit = $LASTEXITCODE
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
if ($matrixExit) { exit $matrixExit }
exit $testExit
