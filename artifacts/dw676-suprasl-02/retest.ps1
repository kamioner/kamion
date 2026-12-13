$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$stage="$PSScriptRoot/staging"
$archive="$PSScriptRoot/fixtures.tar"
git archive --format=tar --output=$archive HEAD tools/ui tools/refs tools/qa research/led-tenders-0216b research/mistral/p3-buildings-2/manifest_v2.csv artifacts/codex-road-synthesis-s25/pomiary.json 'game/Assets/_Project/**/*.cs' 'game/Assets/_Project/**/*.json' tests/gis 'Data/*.json' ':!Data/Regions' ':!Data/raw'
if ($LASTEXITCODE) {throw 'archive'}
& "$env:SystemRoot/System32/tar.exe" -xf $archive -C $stage
if ($LASTEXITCODE) {throw 'tar'}
Remove-Item -LiteralPath $archive
$f="$stage/tools/worldgen/qa/route_obstacles.py"
(Get-Content tools/worldgen/qa/route_obstacles.py -Raw).Replace('miss += 1','miss += 1; print("missing surface", len(zs), p, "of", len(route))') | Set-Content $f
pwsh -NoProfile -File "$PSScriptRoot/run-offline.ps1" -Step review
exit $LASTEXITCODE

