# Leńce — odbiór warunkowy offline

Gałąź tile-bialystok-bacieczki-lence-s25. ADR 0382. Na wejściu tylko sources.authored.json w regionie. Na wyjściu pełny prostokąt, przejazd kontrolny i świat obu tierów. Brak zgody na samodzielny start HGV do próby w grze.

## Pomiary
- 12 wejść, 471 395 725 B, kontrola SHA w private.log. NMT 2025, PL-EVRF2007-NH, kotwica [773899,600319,129.77]. Bbox EPSG:2180 [772875,599295,774923,601343]. PRG z planu 9646,03 m², uproszczony Data/Admin 9627,23 m².
- 0 → 62 węzły, 64 krawędzie, 227 budynków. R16 2049² i RGB 8192², bez luk. SHA256.txt oraz review.log potwierdzają zgodność z manifestami. Build regionu 31,62 s z cache po wcześniejszym parsowaniu PBF. Build świata 462,73 s. Derived 729 086 145 B.
- High 0 → 64 GLB, 448 097 608 B. Low 0 → 64 GLB, 179 771 644 B. Szacunki z 7 kamer do 926 236 / 246 379 trójkątów, 0 przekroczeń nawet dolnych progów roboczych docs/06 (1,5 mln / 400 tys.). Bez pomiaru FPS.
- 77 testów budżetowych i 61 GIS (seam_z, seams_0224, route_connectivity) przeszło. Nie uruchomiono pełnego tests/gis, który wymaga zatwierdzonej kopii bazowej innych regionów. Poza trasą 3 lane_blind_end przy n2183703798, n2185996779, n3119165992. Ściany terenu >0,15 m wynoszą 0.

## Droga
S [773657.289,599295] → n2185237523 [774153.47,599502.743], 6 węzłów, 272 punkty, 543 m. Test przeszkód dał 0 kolizji, 0 wizualnych i 0 braków powierzchni. [OSM 208195563](https://api.openstreetmap.org/api/0.6/way/208195563.json) v12 i podlaskie-261108 zgodne (latest.json, south.log). Brak relacji zakazów. Tonaż, wysokość, oznakowanie, dostęp HGV i działka UNVERIFIED. Bez dodanego zlecenia.

Na torze kontrolnym minimalny promień z trzech próbek co 10 kroków po zagęszczeniu wynosi 15,57 m, przybliżenie geometrii trasy. W km 0+478–484 model prawej strony naczepy ma 14 punktów kategorii kerb (utwardzona powierzchnia poza jezdnią). Model manewru o 0,75 m w lewo przy s=474 m na odcinku ±15 m usuwa wszystkie 14 bez wjazdu na przeciwny pas. 5231 punktów, 76 pominiętych przy szwie. To próba w swing.log, eksport pozostaje na osi pasa. Lider powinien sprawdzić przejazd ręczny i autopilota.

## Szew i obrazy
NMT na S 2049/2049, maks. błąd 0,000374 m. seam.json zawiera 5 przecięć S, 2 E, 1 N i 0 W. Sąsiad bialystok-bacieczki-polnoc ma tylko pin. pair.md mierzy 0 par, ciągłość między światami pozostaje otwarta. Obejrzano axis.png, maps.jpg i views.jpg. Wlot boczny i łuk odpowiadają geometrii ortofoto. Widoki S i PRG urywają się na granicy kafla. Sprawdzić dojazdy placu przy PRG po włączeniu sąsiada. Unity, VQA High clear/overcast i Win64 oczekują na lidera.

## Przekazanie
Skrypt stage-tile odrzucił fizyczne C: (stage.log). Trzy junctiony do main pozostały nietknięte. Ze względu na zakaz zapisu do docelowych derived i generated produkcja jest w prywatnym katalogu. Zachować worktree do przejęcia danych. Lider przenosi generated/ z tego raportu do Data/Regions/bialystok-bacieczki-lence/generated oraz offline/Data/raw/derived/bialystok-bacieczki-lence z worktree do własnego stagingu. W Git są pliki regionu, manifest far-field, ADR, STATUS i dowody. Trzy manifesty wejściowe pozostały zgodne. Po sprawdzeniu szwu i manewru lider integruje region_menu, region_catalog, build_regions, route_links i tile_graph. Opcjonalnych zasobów nawigacji nie przeniesiono.

Reprodukcja z katalogu worktree w pwsh. time.txt zawiera szczegóły poleceń, w tym pierwsze błędy punktów QA i kodowania szwów, usunięte przy ponowieniu.

~~~powershell
$rid='bialystok-bacieczki-lence'
$a="artifacts/$rid"
$box="$a/offline"
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
$env:PYTHONUTF8='1'
& "./$a/private.ps1"
& $wg -B "$box/tools/worldgen/wave_inputs.py" artifacts/codex-bialystok-prep-s25/wejscia --tiles $rid --write
& $wg -B "$box/tools/worldgen/build_region.py" --region $rid --offline-index
& $wg -B "$a/control.py"
& $wg -B "$a/south.py"
$owner="tile-$rid-s25"
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) {throw 'slot'}
try { & "./$a/heavy.ps1" } finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner }
Copy-Item "$box/$a/junctions" $a -Recurse -Force
Copy-Item "$box/docs/reports/map/$rid*.png" $a
& $wg -B "$a/review.py"
~~~
