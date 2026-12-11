function Invoke-LenceStep($log) {
 $t=Get-Date
 & $wg -B @args *> "$a/$log.log"
 $code=$LASTEXITCODE
 "$code $((Get-Date)-$t) $args" | Add-Content "$a/time.txt"
 Get-Content "$a/$log.log" -Tail 4
 if($code){throw $log}
}
Invoke-LenceStep check "$box/tools/worldgen/roads/build_world.py" --region $rid --check-route
Invoke-LenceStep world "$box/tools/worldgen/roads/build_world.py" --region $rid --context --refresh-restrictions
Invoke-LenceStep export "$box/scripts/export-route.py" --region $rid
Invoke-LenceStep qa "$box/tools/worldgen/qa_report.py" --region $rid
Invoke-LenceStep obstacles "$box/tools/worldgen/qa/route_obstacles.py" --tiles $rid --out "$a/obstacles.json"
