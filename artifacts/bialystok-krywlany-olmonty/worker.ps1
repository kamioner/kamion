$env:PYTHONUTF8='1'
$rid='bialystok-krywlany-olmonty';$ev="artifacts/$rid";$b="Data/Regions/$rid";$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd';$env:KAMION_OFFLINE='1';
function Invoke-WorldStep($label){
 $t=Get-Date
 & $wg -B -u @args *> "$ev/$label.log"
 $rc=$LASTEXITCODE
 Add-Content "$ev/run.txt" "$t $args exit=$rc seconds=$(((Get-Date)-$t).TotalSeconds)"
 Get-Content "$ev/$label.log" -Tail 6
 if($rc){throw $label}
}
Invoke-WorldStep check tools/worldgen/roads/build_world.py --region $rid --check-route
Invoke-WorldStep world tools/worldgen/roads/build_world.py --region $rid --context --refresh-restrictions
Invoke-WorldStep export scripts/export-route.py --region $rid
Add-Content STATUS.md "Olmonty build_world i eksport zakończone.`nDalej: & '$wg' -B tools/worldgen/qa_report.py --region $rid" -Encoding utf8
git add STATUS.md $b
git add -f "$ev/run.txt" "$ev/check.log" "$ev/export.log"
git commit -m 'wip(olmonty): wygeneruj świat i trasę'
try { Invoke-WorldStep qa tools/worldgen/qa_report.py --region $rid } catch { Write-Warning $_ }
try { Invoke-WorldStep junction tools/worldgen/qa/junction_topview.py --region $rid --out "$ev/junctions" } catch { Write-Warning $_ }
try { Invoke-WorldStep closures tools/worldgen/qa/edge_closures_check.py $rid } catch { Write-Warning $_ }
try { Invoke-WorldStep obstacles tools/worldgen/qa/route_obstacles.py --tiles $rid --out "$ev/route_obstacles.json" } catch { Write-Warning $_ }
foreach($n in 'bialystok-krywlany','dw678-01','bialystok-dojlidy-izabelin'){
 if(Test-Path "Data/Regions/$n/region.yaml"){
 try { Invoke-WorldStep "seam-$n" tools/worldgen/qa/seams.py --tiles "$rid,$n" --json "$ev/seam-$n.json" --md "$ev/seam-$n.md" } catch { Write-Warning $_ }
 }
}
Invoke-WorldStep budget-after -m pytest -rs -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Invoke-WorldStep measurements "$ev/measure.py"
Invoke-WorldStep gis -m pytest -rs -p no:cacheprovider -q tests/gis/test_seams_0224.py tests/gis/test_seam_taper_0275.py tests/gis/test_stage_turn_restrictions.py
