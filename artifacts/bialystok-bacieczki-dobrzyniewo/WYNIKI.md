# Bacieczki / Dobrzyniewo — ADR 0379

Gałąź tile-bialystok-bacieczki-dobrzyniewo-s25, baza 6de225885. Wynik offline częściowy. Nie włączać jako sprawdzonego startu ciężarówki.

## Przekazanie

W katalogu Data/Regions/bialystok-bacieczki-dobrzyniewo był wyłącznie pin NMT 2025. Doszły region.yaml, terrain.json, ortho.json, roads.graph.json, buildings.geojson, build_manifest.json, overrides.yaml, junction_checks.authored.json, route_endpoints.json, route_start.json i turn_restrictions.json. Bez zmian wspólnych manifestów. ADR 0379, STATUS.md i niniejsze dowody w gałęzi.

stage-tile.ps1 -CheckOnly potwierdził 15 plików, 588213720 B. Zapis na C odrzucony (stage.log). Pozostawiłem junctiony do main bez zmian. Prywatna kopia w podkatalogu offline tego raportu, utworzona przez private.ps1 i uzupełniona kopiami bibliotek art-source/world oraz danych testowych. Zakaz zapisu do roboczego Data/raw/derived i Data/Regions/*/generated zachowany. Przed usunięciem worktree lider musi odebrać z offline oba katalogi wskazane w SHA256SUMS. Dziesięć JSON generated w Git pod artifacts, 248 plików derived tylko lokalnie. Razem 728350430 B, 258/258 SHA-256 po GIS. Weryfikacja z katalogu worktree w PowerShell:

~~~powershell
$rid='bialystok-bacieczki-dobrzyniewo'
$a="artifacts/$rid"
$x="$a/offline"
foreach($line in Get-Content "$a/SHA256SUMS"){
  $h,$file=$line -split '  ',2
  if((Get-FileHash "$x/$file").Hash -ne $h){throw $file}
}
~~~

Lider przenosi produkty do odpowiadających ścieżek w integracji, dodaje ID i etykietę „Białystok — Bacieczki / Dobrzyniewo” do region_menu i region_catalog, aktualizuje build_regions, route_links i tile_graph, sprawdza KRTG/KNAV. Rejestr już istnieje. Po spięciu powtórzyć GIS, szew E, import Win64, VQA High clear/overcast i przejazdy w obu dozwolonych kierunkach. Nie wykonywałem Unity ani VQA, brak sceny bazowej. Nie kopiowałem do main.

## Pomiary

- EPSG:2180 [770827,597247,772875,599295], kotwica [771851,598271,113.09] PL-EVRF2007-NH. Raster 8192², teren 2049², 0 braków. Graf 93 węzły, 91 krawędzi, 446 budynków. Poza główną składową 17 węzłów i 11 krawędzi. Pięć lane_blind_end poza trasą.
- High 64 GLB 468738744 B, Low 64 GLB 185398012 B. Maksima estymacji klatek 1130489 i 356681 trójkątów. Wzorzec High z test_budget_0221 dla regionu C to 2000000. Brak pomiaru FPS.
- Trasa S–N Dobrzyniewska–Królewska, 2139,66 m po osiach PBF, 24 węzły QA, 1071 punktów eksportu, 2140,9 m. Zero kolizji, przeszkód wizualnych i podejrzanych par zamknięć. Dwa braki powierzchni są poza kwadratem ±1024 m (trace.log). Legalność i ruch wahadłowy UNVERIFIED.
- Knyszyńska 6 dróg, 0 FAIL, 1 UWAGA na 310632174 (21 cm NMT, kikut 1,4 m). Na trasie przekrój 6,5 m po obu stronach, różnica terenu 4 cm. DK65-02 jedna droga, 0 FAIL, z_terrain sąsiada brak. Wschód 260806576 i północ UNVERIFIED.
- Obejrzane PNG i sześć par ORTO–GLB w junctions. Na S i E osie dochodzą do granicy. Na N widać równoległy dojazd. Na W słabo czytelny ślad w polu. W kadrze alternating widoczna jezdnia mostu, brak widocznego cieku w rzucie GLB. Sprawdzić wodę i organizację ruchu. Królewska 771345/598880,2 ma sygnał przesunięcia 4,38 m (5 próbek, IQR 0,88 m), BDOT oddalony od osi o 0,1 m. Bez automatycznego przesuwania drogi. Brak odnogi 222579338 w GLB przy 207645613, plac za granicą E. Bez zlecenia, promień i ograniczenia UNVERIFIED.
- Budżety w worktree 77/77. Pełny GIS w prywatnej kopii po uzupełnieniu wejść 5004 passed, 47 failed, 145 skipped, 1 xfailed (8287,24 s). Lista failures.txt i gis2.log. Cztery testy katalogu wskazują brak ID (city_budget_s25, region_catalog_0267 ×2, start_clear_0262). Kopia nie zawiera m.in. research/mistral/p3-buildings-2/manifest_v2.csv (typology), części raportów innych regionów i NMT DK65-04. Pozostałe wyjątki niepotwierdzone jako bazowe, brak równoważnego przebiegu kontrolnego. Nie traktować pełnego GIS jako zielonego.

## Polecenia i dowody

Z worktree, po stagingu, z biblioteką świata w offline/art-source/world. Pierwszy udany build_region 35,21 s z cache OSM. Czasy i kody kolejnych kroków w times.txt, w tym ponowienia po uzupełnieniu wejść. SHA wejść w private.log i audit.log. PBF © OpenStreetMap contributors ODbL 2026-11-08, NMT i ORTO Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl).

~~~powershell
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
$w="$x/tools/worldgen"
& $wg -B "$a/audit.py"
& $wg -B tools/worldgen/wave_inputs.py artifacts/codex-bialystok-prep-s25/wejscia --tiles $rid --write
& $wg -B "$w/build_region.py" --region $rid --offline-index
$owner="tile-$rid-s25"
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if($LASTEXITCODE){throw 'Brak slotu'}
try {
  & $wg -B "$w/roads/build_world.py" --region $rid --check-route
  & $wg -B "$w/roads/build_world.py" --region $rid --context --refresh-restrictions
  & $wg -B "$x/scripts/export-route.py" --region $rid
  & $wg -B "$w/qa_report.py" --region $rid
  & $wg -B "$w/qa/edge_closures_check.py" $rid
  & $wg -B "$w/qa/route_obstacles.py" --tiles $rid --out "$a/obstacles.json"
  & $wg -B "$w/qa/junction_topview.py" --region $rid --out "$a/junctions" --px 600
  foreach($n in 'dk65-02','bialystok-knyszynska'){
    & $wg -B "$w/qa/seams.py" --tiles "$rid,$n" --json "$a/seam-$n.json" --md "$a/seam-$n.md"
  }
  & $wg -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
  Push-Location $x
  try { & $wg -B -m pytest -q -p no:cacheprovider tests/gis } finally { Pop-Location }
} finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner }
~~~
