# PowerShell 7. Optional local dependency for test_ktl_export:
# uv pip install --target artifacts/gis/deps --python-version 3.12 lz4==4.4.5
param([string]$Wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd')
$ErrorActionPreference = 'Stop'
Push-Location "$PSScriptRoot/.."
$old = $env:PYTHONPATH
try {
    $env:PYTHONPATH = "$PWD/artifacts/gis/deps;$old"
    & $Wgpy scripts/gis_parallel.py $Wgpy
    exit $LASTEXITCODE
} finally {
    $env:PYTHONPATH = $old
    Pop-Location
}
