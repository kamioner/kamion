$rid='bialystok-dojlidy-solniczki';$ev="artifacts/$rid";$b="Data/Regions/$rid";$main='C:/Users/matma/Documents/Claude/kamion';$wg="$main/scripts/cli-jobs/wgpy.cmd";$prep='artifacts/codex-bialystok-prep-s25';$plan="$main/$prep/wejscia";$owner="tile-$rid-s25";$env:KAMION_OFFLINE='1'; $lab="$ev/lab";$env:PYTHONUTF8='1'; $d="$lab/$b";$raw="$lab/Data/raw/derived/$rid"; 
$env:GIT_CEILING_DIRECTORIES=(Resolve-Path $ev).Path
& $wg -B "$ev/fixtures.py"
if($LASTEXITCODE){throw 'fixtures'}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'slot'}
try {

    & $wg -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py *> "$ev/budget-after.log"
    Get-Content "$ev/budget-after.log" -Tail 4
    Push-Location artifacts/bialystok-dojlidy-solniczki/lab
    & $wg -B -m pytest -q --continue-on-collection-errors -p no:cacheprovider tests/gis *> ../gis.log
    Get-Content ../gis.log -Tail 12
} finally {
    Pop-Location
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}

