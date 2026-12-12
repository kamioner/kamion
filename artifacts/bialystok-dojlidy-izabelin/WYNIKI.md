# Kafel 17 — Dojlidy / Izabelin

Wynik częściowy offline. Gałąź tile-bialystok-dojlidy-izabelin-s25. Bez pushowania i scalania.

## Co powstało

Przed pracą w Data/Regions/bialystok-dojlidy-izabelin był tylko sources.authored.json. Doszły region.yaml, build_manifest.json, terrain.json, ortho.json, roads.graph.json, buildings.geojson, route_endpoints.json, route_start.json, junction_checks.authored.json i turn_restrictions.json. Pozostałe zmiany obejmują ADR 0377, STATUS.md i niniejszy katalog. Zachowano pin NMT 2025 i indeksy z bazy.

Staging -CheckOnly potwierdził 15 plików, 595224913 B. stage-tile odmawia zapisu na C:, a junctiony prowadzą do main. Zgodnie z zakazem zapisu do derived i generated w projekcie produkty są w prywatnej kopii pod artifacts/bialystok-dojlidy-izabelin/offline/Data. raw/derived/bialystok-dojlidy-izabelin ma 248 plików, 928347297 B. Regions/bialystok-dojlidy-izabelin/generated ma 10 plików, również w generated.tar.gz. Nie usuwać worktree przed odebraniem danych. input.sha256 i products.sha256 zawierają sumy względem offline. Dowody tylko w worktree zgodnie z ograniczeniem zapisu.

## Pomiary

- Bbox [779019,587007,781067,589055] i kotwica [780043,588031,147.21] zgodne z kartą i NMT. ORTO 2024 RGB 8192², 0,25 m. R16 2049², 0 braków. SHA obu produktów sprawdzone z metadanymi.
- 126 węzłów, 132 krawędzie, 596 budynków. Od zera chunków do 64 High (562342412 B) i 64 Low (265805260 B), bez far field w tych sumach. 7 kamer, maksima estymacji 1995320 / 433766 trójkątów. Zero przekroczeń górnych progów WORKING_VALUE 2000000 / 600000 z mesh_budget.note. Zapas High 4680. Test 0221 mierzy region C osobno. FPS UNVERIFIED.
- Mickiewicza N–E 810,103 m w grafie, 3 węzły, 406 punktów eksportu. route_obstacles 0 kolizji, 0 przeszkód wizualnych, 0 braków podłoża. edge_closures_check 0 podejrzanych par. Przypięty podlaskie-261108.osm.pbf zwrócił 0 relacji zakazów. Graf opisuje 50 i 70 km/h na Mickiewicza, 30 na Olmonckiej i 50 na Olmontach. To wartości modelu, część domyślna. Na 977514049 najmniejszy promień okręgu przez trzy kolejne punkty osi 42286,59 m opisuje niemal prostą drogę. Nie mierzy skrętu zestawu. Aktualne znaki, skrajnia, tonaż, legalność wjazdu, promień manewru i działka UNVERIFIED. Brak bieżącej weryfikacji terenowej.
- corridor.txt potwierdza 2260,275 m W–E po dwukierunkowych krawędziach. Brak próby przejazdu i pomiaru kolizji na tym ciągu. W portals.json jest 11 portali, N 1, E 5, W 5, S 0 także dla niższych klas grafu.
- N Dojlidy 977514050 (780699,99 / 589055), delta osi 0, po obu stronach 2 × 3 m, 0 FAIL. Wysokość 156,96 m u nas, po stronie Dojlid null. Z oraz pobocze w playerze pozostają otwarte. E Dojlidy Górne 208415200 i 977514049, W Krywlany-Olmonty 1390698138 zgodne z kartą do centymetra. Brak grafów sąsiadów E/W w bazie, szwy UNVERIFIED.
- Obejrzano cztery mapy PNG i pięć zestawień ortofoto–GLB. Kierunek leśnej osi Mickiewicza i przebieg przez zabudowę Olmont zgodne wizualnie. Korony drzew ograniczają ocenę krawędzi. Przy Olmonckiej widoczne odnogi i zmiana nawierzchni, lokalne dojazdy wymagają kontroli w grze. world.log zgłasza brak skanów brushed_concrete i corrugated_iron_03 oraz zastępcze materiały elementów ulicznych i cokołu.
- Budżety 77/77 w 87,13 s. Dodatkowe GIS 293 zaliczone, 1 błąd w 618,79 s. test_wave_offline.py:111 oczekuje słownika bez margin_samples, bazowy build_region.py zwraca dodatkowe margin_samples=0 na syntetycznej próbce. Oba pliki bez zmian. Pełne tests/gis odłożone z powodu braku zatwierdzonej prywatnej kopii pozostałych regionów.

## Odtworzenie w świeżej kopii na tej gałęzi

~~~powershell
$rid='bialystok-dojlidy-izabelin'
$a="artifacts/$rid"
$x="$a/offline"
$w='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
pwsh -File "$a/private.ps1"
& $w "$x/tools/worldgen/wave_inputs.py" (Resolve-Path artifacts/codex-bialystok-prep-s25/wejscia) --tiles $rid --write
& $w "$x/tools/worldgen/build_region.py" --region $rid --offline-index
pwsh -File "$a/world.ps1"
pwsh -File "$a/qa.ps1"
& $w "$a/corridor.py"
pwsh -File "$a/gis.ps1"
~~~

build_region 38 s po uzupełnieniu Admin i Overrides oraz rozgrzaniu cache. build_world 841 s zegarowo, eksport 4 s. run.txt zawiera też pierwszą próbę bez lod_policy i błędy pierwszej serii QA. qa.ps1 powtarza trzy kontrole po uzupełnieniu wejść i kodowania UTF-8. Wyniki końcowe w obstacles.log, route_obstacles.json, views.log, junctions i north.md. Slot zwolniony.

## Lider

Odebrać prywatne produkty i sprawdzić products.sha256 przed przeniesieniem. Uzgodnić bazowy test fallback. Po zebraniu sąsiadów powtórzyć seams dla N/E/W, sprawdzić obie niwelety GLB i ograniczenia KRTG. Zintegrować region_menu, region_catalog, build_regions, route_links i tile_graph po potwierdzeniu przejazdów. Import Win64, PHONE_RUN, VQA High clear/overcast i przejazdy w obu dozwolonych kierunkach oczekują na lidera. Nowy kafel bez sceny bazowej. Przed odbiorem wizualnym uzupełnić skany i sprawdzić wydajność.
