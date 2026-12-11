$ErrorActionPreference='Stop'
$rid='bialystok-bacieczki-lence'
$a="artifacts/$rid"
$box="$a/offline"
$prep='artifacts/codex-bialystok-prep-s25'
. "./$prep/stage-tile.ps1" -Region $rid -Root $PWD -CheckOnly
foreach ($rel in $copies.Keys) {
  if ($rel -notmatch '^Data/raw/(gugik|osm|derived)/' -or $rel.Contains('..')) {throw $rel}
  $dest=Join-Path $box $rel
  New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
  if (!(Test-Path $dest)) { Copy-Item -LiteralPath $copies[$rel].Source -Destination $dest }
  if (!(Test-Record $copies[$rel].Record $dest)) {throw $rel}
  "$((Get-FileHash $dest).Hash) $rel"
}
foreach ($dirName in 'tools/worldgen','Data/SourceManifests',"Data/Regions/$rid",'Data/Plans') {
  robocopy $dirName "$box/$dirName" /E /XJ /XD .venv __pycache__ /NFL /NDL /NJH /NJS | Out-Null
  if ($LASTEXITCODE -ge 8) {throw $dirName}
}
Copy-Item Data/Admin "$box/Data/" -Recurse -Force
Copy-Item Data/Overrides,Data/Streaming,Data/*.json "$box/Data/" -Recurse -Force
foreach ($folder in 'art-source/world','game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming','docs/reports/map','scripts') {
 robocopy $folder "$box/$folder" /E /XJ /NFL /NDL /NJH /NJS | Out-Null
 if ($LASTEXITCODE -ge 8) {throw $folder}
}
