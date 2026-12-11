function Invoke-LenceStep($log) {
 $t=Get-Date
 & $wg -B @args *> "$a/$log.log"
 $code=$LASTEXITCODE
 "$code $((Get-Date)-$t) $args" | Add-Content "$a/time.txt"
 Get-Content "$a/$log.log" -Tail 4
 if($code){Write-Warning $log}
}
Invoke-LenceStep check "$box/tools/worldgen/roads/build_world.py" --region $rid --check-route
Invoke-LenceStep world "$box/tools/worldgen/roads/build_world.py" --region $rid --context --refresh-restrictions
Invoke-LenceStep export "$box/scripts/export-route.py" --region $rid
Invoke-LenceStep qa "$box/tools/worldgen/qa_report.py" --region $rid
Invoke-LenceStep obstacles "$box/tools/worldgen/qa/route_obstacles.py" --tiles $rid --out "$a/obstacles.json"
Invoke-LenceStep junction "$box/tools/worldgen/qa/junction_topview.py" --region $rid --out "$a/junctions"
Invoke-LenceStep seam "$box/tools/worldgen/qa/seams.py" --tiles "$rid,bialystok-bacieczki-polnoc" --json "$a/pair.json" --md "$a/pair.md"
Invoke-LenceStep budget -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Invoke-LenceStep gis -m pytest -p no:cacheprovider -q tests/gis/test_seam_z.py tests/gis/test_seams_0224.py tests/gis/test_route_connectivity.py
Invoke-LenceStep combo "$a/combo.py"
