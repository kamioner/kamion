$ErrorActionPreference = 'Stop'
$rid = 'bialystok-piaski'
$offline = 'artifacts/bialystok-piaski/offline'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUNBUFFERED = '1'
$env:PYTHONUTF8 = '1'
function Run-Wg {
    & $wg -B @args
    if ($LASTEXITCODE) { throw "wgpy $LASTEXITCODE dla $args" }
}
Run-Wg "$offline/tools/worldgen/wave_inputs.py" "$PSScriptRoot/plan" --tiles $rid --write
Run-Wg "$offline/tools/worldgen/build_region.py" --region $rid --offline-index
