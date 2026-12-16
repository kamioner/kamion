# tile-podlaskie-064-104-s25 — Podlaskie, pole 324/573

Etap 1, priorytet 324 w kolejce kart (plan.csv nr 271). Ośrodek odniesienia wg planu — brak w planie. ADR dla zadania — do przydziału przez lidera.

Połączenie 13 od podlaskie-065-103 do podlaskie-059-111. Sprawdź ciągłość drogi na kolejnych szwach.

- Ustaw `$rid = 'podlaskie-064-104'`. Siatka ADR 0203 (-36, 4), EPSG:2180 bbox [703243 603391 705291 605439], kotwica 704267 604415, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2007 2006, gmin 2006042 2007052.
- OSM podlaskie-261108. Odcinki [m] — DK63=148.1. Przykładowe ref/way — DK63/287235545. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 3.9601 km. Liczba budynków wg planu — 187 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-065-104 (karta 323). Szwy — W podlaskie-063-104 · E podlaskie-065-104 · S podlaskie-064-103 · N podlaskie-064-105.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-105-A-a-3-2, N-34-105-A-a-3-4, N-34-105-A-a-4-1, N-34-105-A-a-4-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Rogienice Wielkie (wieś) | 0401443 | 1510858 |
| Nagórki (wieś) | 0403784 | 1455905 |
| Murawy (wieś) | 0403755 | 610028 |
| Stary Drożęcin (wieś) | 0404039 | 543822 |
| Pasieki (część wsi) | 0403809 | 337986 |
| Piętak (część wsi) | 0401489 | 88710 |
| Popki (wieś) | 0401414 | 73691 |
| Pod Borem (część wsi) | 0403778 | 637 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-064-104-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-064-104/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-064-104*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-064-104-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
