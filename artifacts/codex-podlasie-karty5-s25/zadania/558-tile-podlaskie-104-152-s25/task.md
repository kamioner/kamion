# tile-podlaskie-104-152-s25 — Podlaskie, pole 558/573

Etap 2, priorytet 558 w kolejce kart (plan.csv nr 530). Ośrodek odniesienia wg planu — Sejny. ADR dla zadania — do przydziału przez lidera.

Sprawdź dojazd do centrum lub strefy i możliwość zawracania zestawu.

- Ustaw `$rid = 'podlaskie-104-152'`. Siatka ADR 0203 (4, 52), EPSG:2180 bbox [785163 701695 787211 703743], kotwica 786187 702719, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2009, gmin 2009011 2009052.
- OSM podlaskie-261108. Odcinki [m] — DW653=2109.6. Przykładowe ref/way — DW653/317748548 DW653/180680405. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 7.1346 km. Liczba budynków wg planu — 168 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-103-152 (Data/Regions), podlaskie-105-152 (karta 504), podlaskie-104-151 (karta 501). Szwy — W podlaskie-103-152 · E podlaskie-105-152 · S podlaskie-104-151 · N podlaskie-104-153.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-71-D-a-4-2, N-34-71-D-a-4-4, N-34-71-D-b-3-1, N-34-71-D-b-3-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Zaleskie (wieś) | 0768422 | 1748604 |
| Kolonia (kolonia) | 0768439 | 1157487 |
| Posejny (wieś) | 0768280 | 642896 |
| Olszanka (wieś) | 0768244 | 390189 |
| Maciejowizna (część wsi) | 1011968 | 108982 |
| Sejny (miasto) | 0977918 | 94406 |
| Zaruby (wieś) | 0768445 | 64957 |
| Gawiniańce (wieś) | 0768014 | 60452 |
| Poćkuny (wieś) | 0768250 | 35314 |

Tabela typologii — [research/podlasie/miasteczka/README.md](../../../../research/podlasie/miasteczka/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-104-152-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-104-152/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-104-152*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-104-152-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
