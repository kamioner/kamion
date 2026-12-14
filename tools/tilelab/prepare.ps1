# Kopia wejść #12 tylko do pustego katalogu laboratoryjnego.
$ErrorActionPreference = 'Stop'
$src = 'E:/kamion-wt/build12-s25'
$dst = 'game/Assets/_Generated/World'
$out = 'artifacts/codex-swiat-runtime-s25'
New-Item -ItemType Directory -Force $out,$dst | Out-Null
if (Test-Path "$dst/knyszyn-w") { throw 'Istniejąca kopia regionu. Sprawdź pochodzenie przed użyciem.' }
Copy-Item "$src/game/Assets/_Generated/World/knyszyn-w" $dst -Recurse
Copy-Item "$src/game/Library/LastBuild.buildreport" "$dst/Old.buildreport"
$log = "$src/artifacts/build12-s25/etap2/logs/build-win-20261207-224720.log"
rg "^Level [0-9]+ '" $log | Set-Content "$out/levels.txt"
