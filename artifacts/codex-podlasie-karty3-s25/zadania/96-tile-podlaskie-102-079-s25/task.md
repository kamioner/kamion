# tile-podlaskie-102-079-s25 — Podlaskie, pole 96/160

Etap 2, priorytet 96 w kolejce kart (plan.csv nr 469). Bielsk Podlaski — pole punktu ADMS_P. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-102-079'`. Siatka ADR 0203 (2, -21), EPSG:2180 bbox [781067 552191 783115 554239], kotwica 782091 553215, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2003, gmin 2003011.
- OSM podlaskie-261108. Odcinki [m] — DW659=1492.9 DW684=1957.6 DW689=1187.3. Przykładowe ref/way — DW659/242294570 DW684/173832077 DW684/242987773. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 59.5104 km. Liczba budynków wg planu — 2967 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-101-079 (karta 43), podlaskie-102-080 (karta 41). Szwy — W podlaskie-101-079 · E podlaskie-103-079 · S podlaskie-102-078 · N podlaskie-102-080.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-119-C-b-3-2, N-34-119-C-b-3-4, N-34-119-C-b-4-1, N-34-119-C-b-4-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Ośrodek i wsie z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Bielsk Podlaski (miasto) | 0922685 | UNVERIFIED |

Tabela typologii — [research/podlasie/bielsk-podlaski/README.md](../../../../research/podlasie/bielsk-podlaski/README.md). Drewniane domy szczytem do ulicy, jasne opaski (07, 10, 18, 25). Na osiedlu sprawdź piony balkonów i parking od ulicy (04–06).

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-102-079-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-102-079/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-102-079*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-102-079-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
