$rid='bialystok-starosielce-klepacze'
$owner="tile-$rid-s25"
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
$env:PYTHONIOENCODING='utf-8'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'slot'}
try {
    & "$PSScriptRoot/heavy.ps1"
    & "$PSScriptRoot/qa.ps1"
    foreach($name in 'budgets-after','gis'){
        [string[]]$tests=if($name -eq 'gis'){@('tests/gis')}else{@('tests/gis/test_budget_0221.py','tests/gis/test_typology_0238.py','tests/gis/test_world_v31.py','tests/gis/test_hero_bridge.py')}
        $t=Get-Date
        & $wg -B -c "import os,sys; os.chdir('artifacts/$rid/scratch/run' if '$name'=='gis' else '.');sys.path.insert(0,os.getcwd());import pytest;sys.exit(pytest.main(sys.argv[1:]))" -p no:cacheprovider -q --tb=short @tests *> "$PSScriptRoot/$name.log"
        Add-Content "$PSScriptRoot/times.txt" "$t $name $LASTEXITCODE $(((Get-Date)-$t).TotalSeconds)s $tests"
        Get-Content "$PSScriptRoot/$name.log" -Tail 10
    }
} finally {pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner}


