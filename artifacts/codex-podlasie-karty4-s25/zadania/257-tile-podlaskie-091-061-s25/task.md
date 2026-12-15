# tile-podlaskie-091-061-s25 — Podlaskie, pole 257/260

Etap 2, priorytet 257 w kolejce kart (plan.csv nr 506). Ośrodek odniesienia wg planu — Siemiatycze. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-091-061'`. Siatka ADR 0203 (-9, -39), EPSG:2180 bbox [758539 515327 760587 517375], kotwica 759563 516351, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2010, gmin 2010011 2010092.
- OSM podlaskie-261108. Odcinki [m] — DW690=1459.7. Przykładowe ref/way — DW690/311317150 DW690/31582179. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 5.0291 km. Liczba budynków wg planu — 65 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-092-061 (karta 70), podlaskie-091-060 (karta 117). Szwy — W podlaskie-090-061 · E podlaskie-092-061 · S podlaskie-091-060 · N podlaskie-091-062.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-130-D-a-1-4, N-34-130-D-a-2-3, N-34-130-D-a-3-2, N-34-130-D-a-4-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Czartajew (wieś) | 0039500 | 3340589 |
| Rogawka (wieś) | 0039730 | 671834 |
| Siemiatycze (miasto) | 0923360 | 99776 |
| Grzyby-Orzepy (wieś) | 0039516 | 80095 |
| Klukowo (wieś) | 0039568 | 2010 |

Tabela typologii — [research/podlasie/siemiatycze/typologia.csv](../../../../research/podlasie/siemiatycze/typologia.csv). Sprawdź dojazdy do hal, szerokość bram i place manewrowe przy granicy zabudowy.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-091-061-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-091-061/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-091-061*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-091-061-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
