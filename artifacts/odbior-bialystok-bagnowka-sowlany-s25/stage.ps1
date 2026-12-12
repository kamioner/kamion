$rid='bialystok-bagnowka-sowlany'
$ev=$PSScriptRoot
$p="$ev/p"
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
$ErrorActionPreference='Stop'

. ./artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region $rid -Root $PWD -CacheRoot $PWD -CheckOnly | Tee-Object "$ev/check.txt"
foreach ($key in $copies.Keys){
 $entry=$copies[$key]
 New-Item -ItemType Directory -Force (Split-Path "$p/$key") | Out-Null
 Copy-Item -LiteralPath $entry.Source -Destination "$p/$key"
 if (!(Test-Record $entry.Record "$p/$key")) {throw $key}
}
Get-ChildItem "$p/Data/raw" -File -Recurse | Get-FileHash | ForEach-Object {"$($_.Hash) $($_.Path.Substring($p.Length))"} | Set-Content "$ev/input.sha256"
git ls-files tools/worldgen scripts tests/gis Data/Admin Data/SourceManifests Data/Overrides Data/Streaming Data/Regions/$rid | ForEach-Object {
 [IO.Directory]::CreateDirectory((Split-Path "$p/$_")) | Out-Null
 [IO.File]::Copy("$PWD/$_","$p/$_",$true)
}
Set-Location $p
& $wg -B tools/worldgen/wave_inputs.py "$ev/../codex-bialystok-prep-s25/wejscia" --tiles $rid --write
if ($LASTEXITCODE){throw 'wave'}
& $wg -B -u tools/worldgen/build_region.py --region $rid --offline-index
exit $LASTEXITCODE

