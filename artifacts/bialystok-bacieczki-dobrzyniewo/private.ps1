$ErrorActionPreference='Stop'
$rid=Split-Path $PSScriptRoot -Leaf
$x="artifacts/$rid/offline"
if(Test-Path $x){throw 'Use a fresh private directory'}
New-Item -ItemType Directory $x | Out-Null
git archive --format=tar -o "$x/src.tar" HEAD tools/worldgen scripts/export-route.py Data/SourceManifests Data/Regions/$rid Data/Plans Data/Streaming Data/Admin Data/Overrides
if($LASTEXITCODE){throw 'archive'}
tar -xf "$x/src.tar" -C $x
if($LASTEXITCODE){throw 'tar'}
$ids=@("wave-offline-nmt-$rid","wave-offline-orto-$rid","osm-geofabrik-podlaskie")
$ids+=Import-Csv artifacts/codex-bialystok-prep-s25/wejscia/paczki-powiatowe.csv | Where-Object region -eq $rid | ForEach-Object {"gugik-$($_.paczka)-$($_.teryt)"}
foreach($id in $ids){
 $m=Get-Content "Data/SourceManifests/$id.json" -Raw | ConvertFrom-Json
 foreach($f in $(if($m.files){$m.files}else{$m})){
  $p=$f.local_path
  if($p -notmatch '^Data/raw/(gugik|osm)/[a-zA-Z0-9._/-]+$' -or $p.Contains('..')){throw $p}
  New-Item -ItemType Directory -Force (Split-Path "$x/$p") | Out-Null
  Copy-Item -LiteralPath $p -Destination "$x/$p"
  $hash=(Get-FileHash "$x/$p").Hash
  if($hash -ne $f.sha256){throw $p}
  "$hash $p"
 }
}
