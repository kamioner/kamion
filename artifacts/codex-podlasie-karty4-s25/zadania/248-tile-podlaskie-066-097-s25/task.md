# tile-podlaskie-066-097-s25 — Podlaskie, pole 248/260

Etap 2, priorytet 248 w kolejce kart (plan.csv nr 485). Ośrodek odniesienia wg planu — Łomża. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-066-097'`. Siatka ADR 0203 (-34, -3), EPSG:2180 bbox [707339 589055 709387 591103], kotwica 708363 590079, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2007, gmin 2007022.
- OSM podlaskie-261108. Odcinki [m] — DW645=2163.7 DW679=1531.4. Przykładowe ref/way — DW679/488934923 DW645/97647730 DW645/97515919. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 9.0484 km. Liczba budynków wg planu — 95 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — brak wcześniejszych pól na krawędzi, ustal wlot z liderem. Szwy — W podlaskie-065-097 · E podlaskie-067-097 · S podlaskie-066-096 · N podlaskie-066-098.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-105-C-a-2-4, N-34-105-C-b-1-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Stara Łomża przy Szosie (wieś) | 0401087 | 1539269 |
| Zosin (wieś) | 0401176 | 1226820 |
| Siemień Nadrzeczny (wieś) | 0401012 | 1066908 |
| Giełczyn (wieś) | 0400662 | 330938 |
| Podgórze (wieś) | 0400975 | 30369 |

Tabela typologii — [research/podlasie/lomza/typologia.csv](../../../../research/podlasie/lomza/typologia.csv). Sprawdź dojazdy do hal, szerokość bram i place manewrowe przy granicy zabudowy.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-066-097-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-066-097/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-066-097*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-066-097-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
