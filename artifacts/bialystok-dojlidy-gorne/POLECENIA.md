# Polecenia i lokalizacja produktów

Wykonano na gałęzi `tile-bialystok-dojlidy-gorne-s25`. Start z `013dc5235`, dane ingest dla kafla z `9fe5a40fd`. Katalog główny poleceń to worktree. Wejścia i wyjścia generatorów mają osobny fizyczny katalog `artifacts/bialystok-dojlidy-gorne/staging`.

## Odtworzenie stagingu

1. Z `git show 9fe5a40fd:artifacts/codex-bialystok-prep-s25/wejscia/<plik>.csv` zapisz `queue.csv`, `arkusze.csv`, `cache.csv` i `paczki-powiatowe.csv` w lokalnym `$ev/wejscia` jako UTF-8. Z `git archive 013dc5235` przenieś do stagingu `tools/worldgen`, `scripts/export-route.py`, `scripts/worktree-paths.ps1`, `Data/Admin`, `Data/SourceManifests`, `Data/Overrides`, `Data/Streaming`, `Data/Plans`, `docs/reports/map` i `art-source/world`. Przenieś też plik `game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/route_links.json` do odpowiadającej ścieżki stagingu na potrzeby kontroli przeszkód.
2. Uzupełnij manifesty oryginalnych arkuszy wymienione w `cache.csv` dla tego regionu, przez `git show 9fe5a40fd:Data/SourceManifests/<plik>.json`. Skopiuj trzy regionalne manifesty oraz `sources.authored.json` z gałęzi zadaniowej do stagingu. Współdzielony cache źródeł jest odczytywany przez skrypt, a 15 plików wejścia trafia do zwykłych katalogów prywatnego stagingu.
3. Uruchom po preflight poniższe polecenia. Po `build_region` skopiuj pliki authored kafla do odpowiadającego katalogu stagingu.

```powershell
$rid = 'bialystok-dojlidy-gorne'
$owner = 'tile-bialystok-dojlidy-gorne-s25'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$ev = (Resolve-Path "artifacts/$rid").Path
$iso = "$ev/staging"
$env:KAMION_OFFLINE = '1'
$env:PYTHONUTF8 = '1'
$env:PYTHONUNBUFFERED = '1'
pwsh -NoProfile -File "$ev/stage-private.ps1" -Region $rid -Root $iso -Plan "$ev/wejscia" -CheckOnly
pwsh -NoProfile -File "$ev/stage-private.ps1" -Region $rid -Root $iso -Plan "$ev/wejscia"
& $wg -B "$iso/tools/worldgen/wave_inputs.py" "$ev/wejscia" --tiles $rid --write
& $wg -B "$iso/tools/worldgen/build_region.py" --region $rid --offline-index
& $wg -B "$ev/verify-products.py" $iso "$ev/sha256-geodane.json"
& $wg -B "$ev/graph-audit.py" $iso "$ev/graph-audit.json"
& $wg -B "$iso/tools/worldgen/qa_report.py" --region $rid
& $wg -B "$iso/tools/worldgen/navgraph/build_route_graph.py" --region $rid --restrictions-only --restrictions-out-dir "$ev/restrictions-przed"
pwsh -NoProfile -File scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    & $wg -B "$iso/tools/worldgen/roads/build_world.py" --region $rid --check-route
    if ($LASTEXITCODE) { throw 'check-route' }
    & $wg -B "$iso/tools/worldgen/roads/build_world.py" --region $rid --context --refresh-restrictions
    if ($LASTEXITCODE) { throw 'build_world' }
    & $wg -B "$iso/scripts/export-route.py" --region $rid
    if ($LASTEXITCODE) { throw 'export-route' }
    & $wg -B "$iso/tools/worldgen/qa_report.py" --region $rid
    & $wg -B "$iso/tools/worldgen/qa/junction_topview.py" --region $rid --out "$ev/junctions" --px 470
    & $wg -B "$iso/tools/worldgen/qa/edge_closures_check.py" $rid
    & $wg -B "$iso/tools/worldgen/qa/route_obstacles.py" --tiles $rid --out "$ev/route_obstacles.json"
    & $wg -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
} finally {
    pwsh -NoProfile -File scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
```

Dane binarne i pliki `generated/` powstają w stagingu w podścieżkach zapisanych w manifestach. Przeniesienie do katalogów integracyjnych należy do lidera. Ostemplowane pliki z wejść i zmierzone czasy końcowych uruchomień opisują raport i dzienniki w artefaktach.
