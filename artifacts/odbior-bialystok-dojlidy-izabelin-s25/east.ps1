$rid='bialystok-dojlidy-gorne'
$a="artifacts/odbior-bialystok-dojlidy-izabelin-s25/east"
$x="$a/offline"
. ./artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region $rid -Root $PWD -CheckOnly
if(Test-Path $x){throw 'Użyj pustego katalogu'}
New-Item -Force -ItemType Directory $x | Out-Null
foreach($rel in $copies.Keys){
 $entry=$copies[$rel]
 $dest="$x/$rel"
 New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
 Copy-Item -LiteralPath $entry.Source -Destination $dest
 if(!(Test-Record $entry.Record $dest)){throw $rel}
 "$($entry.Record.sha256)  $rel" | Add-Content "$a/input.sha256"
}
git archive HEAD art-source/world docs/reports/map Data/build_regions.json Data/Regions/bialystok-dojlidy Data/Regions/bialystok-dojlidy-gorne Data/Regions/bialystok-krywlany-olmonty Data/Overrides Data/Admin tools/worldgen scripts Data/SourceManifests Data/Plans Data/Regions/$rid Data/Streaming | tar -xf - -C $x
if($LASTEXITCODE){throw 'git archive'}


