# tile-podlaskie-101-117-s25 — Podlaskie, pole 138/160

Etap 2, priorytet 138 w kolejce kart (plan.csv nr 632). Janów — pole punktu ADMS_P. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-101-117'`. Siatka ADR 0203 (1, 17), EPSG:2180 bbox [779019 630015 781067 632063], kotwica 780043 631039, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2011, gmin 2011022.
- OSM podlaskie-261108. Odcinki [m] — DW671=2167.1. Przykładowe ref/way — DW671/401550218 DW671/250863128 DW671/73900513. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 9.1307 km. Liczba budynków wg planu — 556 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — brak wcześniejszych pól na krawędzi, ustal wlot z liderem. Szwy — W podlaskie-100-117 · E podlaskie-102-117 · S podlaskie-101-116 · N podlaskie-101-118.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-95-C-b-2-1, N-34-95-C-b-2-3, N-34-95-C-b-2-4. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Ośrodek i wsie z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Janów (osada) | 0030350 | 3096423 |
| Jasionowa Dolina (wieś) | 0030372 | 16473 |
| Marchelówka (wieś) | 0030478 | 5622 |
| Nowy Janów (wieś) | 0030509 | 338165 |
| Trofimówka (wieś) | 0030685 | 611129 |
| Chorążycha (wieś) | 1012494 | 126493 |

Tabela typologii — [research/podlasie/miasteczka/typologia-grupa5.csv](../../../../research/podlasie/miasteczka/typologia-grupa5.csv). janow — front dwóch wież na osi placu i osobny drewniany dom z facjatą (w0 w1)

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-101-117-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-101-117/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-101-117*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-101-117-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
