# tile-podlaskie-074-079-s25 — Podlaskie, pole 544/573

Etap 1, priorytet 544 w kolejce kart (plan.csv nr 452). Ośrodek odniesienia wg planu — brak w planie. ADR dla zadania — do przydziału przez lidera.

Sprawdź włączenia do osi S/DK i ciągłość dojazdów lokalnych.

- Ustaw `$rid = 'podlaskie-074-079'`. Siatka ADR 0203 (-26, -21), EPSG:2180 bbox [723723 552191 725771 554239], kotwica 724747 553215, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2013, gmin 2013033.
- OSM podlaskie-261108. Odcinki [m] — DK63=243.9 DW690=2753.7. Przykładowe ref/way — DW690/97644836 DW690/418340354 DW690/1164667790. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 18.6326 km. Liczba budynków wg planu — 745 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-073-079 (karta 543). Szwy — W podlaskie-073-079 · E podlaskie-075-079 · S podlaskie-074-078 · N podlaskie-074-080.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-117-D-a-2-3, N-34-117-D-a-2-4, N-34-117-D-a-4-1, N-34-117-D-a-4-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Czyżew (miasto) | 0395984 | 2353996 |
| Czyżew-Chrapki (wieś) | 0395978 | 939960 |
| Czyżew-Pociejewo (część miasta) | 0396009 | 645301 |
| Czyżew-Siedliska (wieś) | 0396038 | 462192 |
| Dmochy-Glinki (wieś) | 0396133 | 244620 |
| Czyżew-Złote Jabłko (wieś) | 0396067 | 193536 |
| Czyżew Kościelny (część miasta) | 0395990 | 47815 |
| Dmochy-Bąbole (część wsi) | 0396140 | 38224 |

Tabela typologii — [research/podlasie/miasteczka/README.md](../../../../research/podlasie/miasteczka/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-074-079-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-074-079/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-074-079*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-074-079-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
