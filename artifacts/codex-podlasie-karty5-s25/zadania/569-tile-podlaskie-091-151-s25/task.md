# tile-podlaskie-091-151-s25 — Podlaskie, pole 569/573

Etap 2, priorytet 569 w kolejce kart (plan.csv nr 525). Ośrodek odniesienia wg planu — Suwałki. ADR dla zadania — do przydziału przez lidera.

Sprawdź dojazd do centrum lub strefy i możliwość zawracania zestawu.

- Ustaw `$rid = 'podlaskie-091-151'`. Siatka ADR 0203 (-9, 51), EPSG:2180 bbox [758539 699647 760587 701695], kotwica 759563 700671, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2063 2012, gmin 2012072 2063011.
- OSM podlaskie-261108. Odcinki [m] — DW653=1139.9 DW655=1747.4. Przykładowe ref/way — DW655/262845691 DW655/627035103 DW653/623023099. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 34.8337 km. Liczba budynków wg planu — 571 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-090-151 (w toku wg mapy), podlaskie-091-150 (karta 568). Szwy — W podlaskie-090-151 · E podlaskie-092-151 · S podlaskie-091-150 · N podlaskie-091-152.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-70-D-b-4-1, N-34-70-D-b-4-2, N-34-70-D-b-4-3, N-34-70-D-b-4-4. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Suwałki (miasto) | 0977456 | 3020274 |
| Dąbrówka-Młynek (część miasta) | 0977479 | 757110 |
| Mała Huta (wieś) | 0768965 | 576555 |
| Okuniowiec (wieś) | 0769048 | 521607 |
| Krzywe (wieś) | 0768876 | 75867 |

Tabela typologii — [research/podlasie/miasteczka/README.md](../../../../research/podlasie/miasteczka/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-091-151-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-091-151/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-091-151*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-091-151-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
