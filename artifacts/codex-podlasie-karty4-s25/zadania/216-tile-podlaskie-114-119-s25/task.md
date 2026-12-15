# tile-podlaskie-114-119-s25 — Podlaskie, pole 216/260

Etap 1, priorytet 216 w kolejce kart (plan.csv nr 96). Największe przecięcie ADMS_A — Kruglany. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-114-119'`. Siatka ADR 0203 (14, 19), EPSG:2180 bbox [805643 634111 807691 636159], kotwica 806667 635135, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2011, gmin 2011052.
- OSM podlaskie-261108. Odcinki [m] — DK19=779.6 S19=3000.2. Przykładowe ref/way — S19/1428765118 S19/1455585414 DK19/1455585419. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 14.6157 km. Liczba budynków wg planu — 157 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-113-119 (karta 209). Szwy — W podlaskie-113-119 · E podlaskie-115-119 · S podlaskie-114-118 · N podlaskie-114-120.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-96-A-c-4-4, N-34-96-A-d-3-3, N-34-96-C-a-2-2, N-34-96-C-b-1-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Kruglany (wieś) | 0033264 | 2080201 |
| Chreptowce (wieś) | 0033130 | 1637978 |
| Czuprynowo (wieś) | 0033206 | 321601 |
| Ułeczki (kolonia) | 0033212 | 265181 |
| Łosośna Wielka (wieś) | 0033330 | 96736 |
| Kierkielewszczyzna (kolonia) | 1012554 | 71628 |
| Chreptowce (kolonia) | 0033146 | 70112 |
| Gładowszczyzna (kolonia) | 0033152 | 57800 |
| Wojnowce (wieś) | 0033494 | 34247 |
| Cimanie (wieś) | 0033169 | 23540 |
| Auls (kolonia) | 0033502 | 1 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Porównaj linię frontów, odstępy między zjazdami i układ zabudowy za pierwszym rzędem domów.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-114-119-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-114-119/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-114-119*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-114-119-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
