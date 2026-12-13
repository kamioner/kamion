$env:PYTHONUTF8='1'
$rid='bialystok-dojlidy-izabelin'
$a="artifacts/$rid"
$x="$a/offline"
$wg="$x/tools/worldgen/qa"
$w='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
git archive HEAD game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming | tar -xf - -C $x
& $w "$wg/route_obstacles.py" --tiles $rid --out "$a/route_obstacles.json" *> "$a/obstacles.log"
& $w "$wg/junction_topview.py" --region $rid --out "$PWD/$a/junctions" *> "$a/views.log"
& $w "$wg/seams.py" --tiles "$rid,bialystok-dojlidy" --json "$a/north.json" --md "$a/north.md" *> "$a/seams.log"
