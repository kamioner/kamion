$rid='bialystok-bagnowka-sowlany'
$env:PYTHONUTF8=1
foreach($n in 'bialystok-bagnowka','bialystok-pieczurki-grabowka','dw676-suprasl-03'){
 & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B tools/worldgen/qa/seams.py --tiles "$rid,$n" --json "$PSScriptRoot/$n.json" --md "$PSScriptRoot/$n.md" *> "$PSScriptRoot/$n.log"
 Get-Content "$PSScriptRoot/$n.log" -Tail 4
}
