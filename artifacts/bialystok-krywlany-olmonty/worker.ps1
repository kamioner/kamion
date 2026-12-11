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
