$rid='bialystok-dojlidy-solniczki';$ev="artifacts/$rid";$b="Data/Regions/$rid";$main='C:/Users/matma/Documents/Claude/kamion';$wg="$main/scripts/cli-jobs/wgpy.cmd";$prep='artifacts/codex-bialystok-prep-s25';$plan="$main/$prep/wejscia";$owner="tile-$rid-s25";$env:KAMION_OFFLINE='1'; $lab="$ev/lab";$env:PYTHONUTF8='1'; $d="$lab/$b";$raw="$lab/Data/raw/derived/$rid"; 
$env:GIT_CEILING_DIRECTORIES=(Resolve-Path $ev).Path
$cases=@(Get-Content "$ev/gis.log" | Where-Object {$_ -match '^FAILED '} | ForEach-Object {($_ -split ' ')[1]})
if ($cases.Count -ne 27) {throw 'cases'}
$target=(Resolve-Path $d).Path
if ($target -ne (Join-Path $PWD "$lab/$b").Replace('/','\')) {throw $target}
$hold=Join-Path (Resolve-Path $ev).Path "baseline-hold"
if(Test-Path $hold){throw $hold}
Move-Item -LiteralPath $target -Destination $hold
try {
    Push-Location $lab
    & $wg -B -m pytest -q -p no:cacheprovider @cases *> ../base.log
    Get-Content ../base.log -Tail 1
} finally {
    Pop-Location
    Move-Item -LiteralPath $hold -Destination $target
}
Push-Location $lab
try {
    & $wg -B -m pytest -q -p no:cacheprovider @cases *> ../rerun.log
    Get-Content ../rerun.log -Tail 1
} finally {Pop-Location}
& $wg -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py *> "$ev/budget-final.log"
Get-Content "$ev/budget-final.log" -Tail 1
