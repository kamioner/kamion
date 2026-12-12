$ErrorActionPreference = 'Stop'
$env:PYTHONUTF8 = '1'
$owner = 'tile-bialystok-piaski-s25'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    & $wg -B "$PSScriptRoot/offline/tools/worldgen/roads/build_world.py" --region bialystok-piaski --check-route
    if ($LASTEXITCODE) { throw 'Kontrola trasy zakończyła się błędem' }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
