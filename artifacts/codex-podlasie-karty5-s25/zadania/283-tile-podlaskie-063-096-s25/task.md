# tile-podlaskie-063-096-s25 — Podlaskie, pole 283/573

Etap 1, priorytet 283 w kolejce kart (plan.csv nr 287). Ośrodek odniesienia wg planu — brak w planie. ADR dla zadania — do przydziału przez lidera.

Połączenie 8 od podlaskie-064-099 do podlaskie-066-097. Sprawdź ciągłość drogi na kolejnych szwach.

- Ustaw `$rid = 'podlaskie-063-096'`. Siatka ADR 0203 (-37, -4), EPSG:2180 bbox [701195 587007 703243 589055], kotwica 702219 588031, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2007, gmin 2007022.
- OSM podlaskie-261108. Odcinki [m] — DK63=5594.6 DW677=1797.8 S61=4397.3. Przykładowe ref/way — S61/774695662 DK63/774695662 S61/716027528. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 21.9622 km. Liczba budynków wg planu — 377 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-063-097 (karta 282). Szwy — W podlaskie-062-096 · E podlaskie-064-096 · S podlaskie-063-095 · N podlaskie-063-097.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-105-C-a-1-3, N-34-105-C-a-1-4, N-34-105-C-a-3-1, N-34-105-C-a-3-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Konarzyce (wieś) | 0400780 | 1728214 |
| Boguszyce (wieś) | 0400604 | 1443658 |
| Kisiołki (wieś) | 0400768 | 679197 |
| Mikołajew (kolonia) | 0400797 | 343235 |
| Podolszynie (część wsi) | 0400774 | 82320 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-063-096-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-063-096/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-063-096*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-063-096-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
