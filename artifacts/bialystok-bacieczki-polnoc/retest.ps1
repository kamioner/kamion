$ErrorActionPreference="Stop"
$owner="tile-bialystok-bacieczki-polnoc-s25"
$ev=$PSScriptRoot
$env:KAMION_OFFLINE="1"
$env:PYTHONUTF8="1"
$wg="C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd"
foreach($file in git ls-files artifacts | Where-Object {$_ -match '\.(json|csv|yaml|toml)$' -and $_ -notlike "artifacts/bialystok-bacieczki-polnoc/*"}){
  $target=Join-Path "$ev/offline" $file
  New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
  Copy-Item -LiteralPath $file -Destination $target
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'heavy'}
try {
 Push-Location "$ev/offline"
 & $wg -B -m pytest -q -p no:cacheprovider tests/gis *> "$ev/pytest-gis-r2.log"
 Get-Content "$ev/pytest-gis-r2.log" -Tail 18
} finally {
 Pop-Location
 pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
