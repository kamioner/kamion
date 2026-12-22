# Grajewo DK65 — codex-grajewo-naprawa-s25

Trasa 15 → 0. Odbiór warunkowy. Wstrzymać integrację do potwierdzenia streamingu z 21 i odświeżenia wspólnego grafu. Nie zmieniano kontroli ani progów.

|Kafel|Problemy ogółem / trasa przed → po|Uskoki > 15 cm przed → po|GLB High MiB przed → po|Unity High MB przed → po|
|---|---|---|---|---|
|20|0/0 → 0/0|0 → 0|349,80 → 349,80|140,2 → 140,2|
|22|3/0 → 3/0|0 → 0|370,00 → 370,01|134,8 → 134,8|
|23|119/15 → 102/0|3 do 0,348 m → 0|855,48 → 855,47|458,6 → 458,6|

## Pomiary i dowody

- Baza z raportu codex-grajewo-build-s25, 9a2c3db9ac. Start worktree a07392dd6d bez WIP. Na polecenie lidera git merge main dał FF e3d5de7b13. HANDOVER.md zmienił się wyłącznie w tym FF. Ze względu na zakaz zapisu do generated i zakaz innych scaleń odczytano kontekst OSM, cycleways i streetscape_sources przez git show z gałęzi budowy. Nie włączano jej wygenerowanych plików do Git. Trzy mapy wysokości odtworzone z manifestów z SHA-256 zgodnym z terrain.json. Izolowana kopia generatora i Unity w artifacts/codex-grajewo-naprawa-s25/qa w worktree, import przez kopię skryptu z wgpy.cmd. GLB i metadane wynikowe pozostają tam. Bez zmian ustawień Unity w projekcie. Sloty zwolnione.
- Wyniki pełnego generatora w full20, final22, final23 oraz world20.log, world-final22.log, world-final23.log. Pliki 22.json i 23.json w głównym katalogu są próbami pośrednimi bez instancji. Import 192/192 High w import20.txt, import-final22.txt, import-final23.txt. Rozmiary w check_point.txt. tests-final.txt zawiera 94 PASS z test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge, test_road_consistency, test_grajewo_corridor. git diff --check OK.
- 23 ogółem lane_blind_end 105 → 93, arrow_no_exit 8 → 5, obstacle_in_lane 6 → 4. Na trasie odpowiednio 12 → 0, 3 → 0, 0 → 0. Wszystkie 102 pozostałe poza trasą. Podwójne przypisanie kierunków przy odwróceniu łańcucha poprawione w generatorze. Strzałki odnoszą się do najbliższego wlotu. Lokalne szerokości, promienie i rozstaw pasów mają charakter WORKING_VALUE, zgodność z pomiarem terenowym UNVERIFIED. Skarpy trzech placów asfaltowych OSM mają teraz wspólną normalną narożnika obliczaną z jednostkowych kierunków obu boków. Nie zmieniano audytu uskoków.
- 22 zniknęła kolizja z krawężnikiem na przesuniętym skrzyżowaniu. Pozostały trzy lane_blind_end oznaczone none poza bbox. Zachodni punkt E −1024,22 N −61,13 na 23 trafia w road_gravel na wysokości 121,047 m. Dwa południowe poza granicą o 2,15 i 0,49 m wymagają GLB 21. seam-final.json i txt potwierdzają 10/10 PASS dla 22–23, maks. różnica 0,030 m, na DK65 0,009 m także dla kolizji.
- Obejrzano zestawienia High clear i overcast. Przed w 20.jpg, 22.jpg, 23.jpg ze źródłowych zestawień. Po w after20.jpg, final22.jpg i final23.jpg oraz PNG w 20-*, final22-*, final23-*. Pośrednie after22.jpg i after23.jpg pokazują pojedyncze sceny. Przy 56 m na 22 z rzeczywistym 23 trawa znika, linie i pobocza biegną dalej w obu pogodach. W Unity potwierdzono otwarcie szwu po przygotowaniu kolizji. Na 23 przy 803 m nadal widać wysoki bok chodnika. Na 20 w pojedynczej scenie przy 138 m pozostaje zapora zamkniętego szwu WorldEdge. Nie usuwano zabezpieczenia nad pustką. Potwierdzenie z 21 UNVERIFIED. Brak gotowych GLB 21 w worktree. Przebudowywano wyłącznie 20, 22, 23. Przejazd w playerze, FPS i testy na telefonie UNVERIFIED.

## Zmiany w Git

- tools/worldgen/roads/network.py i tests/gis/test_grajewo_corridor.py — kierunki w łańcuchach dwukierunkowych i regresje.
- tools/worldgen/streetscape/paved.py — geometria narożników skarpy dla wskazanych źródeł.
- Data/Regions/dk65-grajewo-22/overrides.yaml i Data/Regions/dk65-grajewo-23/overrides.yaml — wloty, pasy, place.
- Data/Regions/dk65-grajewo-20/streaming.authored.json i Data/Regions/dk65-grajewo-22/streaming.authored.json — wymagany kontekst sąsiadów.
- STATUS.md — historia kroków.

## Następny krok lidera

Wspólny tile_graph.json nie zawiera tych kafli. Generacja całego grafu na bazie e3d5de7b13 zatrzymuje się na podlaskie-101-117 wymagającym sąsiada. Do QA użyto osobnego tile_graph.qa.json z definicji 19–23 (5 kafli, 4 portale). Nie zastępować nim grafu całej gry. Uzgodnić bazę z codex-grajewo-build-s25 i opublikować świeże produkty z izolacji po rozwiązaniu blokady grafu. Włączyć gotowy świat 21 i wykonać pwsh scripts/visual-qa.ps1 -Scene World_dk65-grajewo-20_High -Tier High -BuildTarget Win64 -Lighting clear -Neighbours dk65-grajewo-21 -Cameras route_s0138 oraz overcast w slotach. Sprawdzić również południowy szew 22 i przejazd 20–23. Zmiana kierunków dotyczy całego generatora, inne światy nie były przebudowywane.
