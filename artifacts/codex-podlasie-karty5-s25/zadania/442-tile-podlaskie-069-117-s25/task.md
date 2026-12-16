# tile-podlaskie-069-117-s25 — Podlaskie, pole 442/573

Etap 1, priorytet 442 w kolejce kart (plan.csv nr 261). Ośrodek odniesienia wg planu — brak w planie. ADR dla zadania — do przydziału przez lidera.

Sprawdź włączenia do osi S/DK i ciągłość dojazdów lokalnych.

- Ustaw `$rid = 'podlaskie-069-117'`. Siatka ADR 0203 (-31, 17), EPSG:2180 bbox [713483 630015 715531 632063], kotwica 714507 631039, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2006 2004, gmin 2004062 2006022.
- OSM podlaskie-261108. Odcinki [m] — S61=4661.4. Przykładowe ref/way — S61/1217362635 S61/1217362636 S61/958839232. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 18.1445 km. Liczba budynków wg planu — 65 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-069-116 (karta 441). Szwy — W podlaskie-068-117 · E podlaskie-070-117 · S podlaskie-069-116 · N podlaskie-069-118.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-93-A-d-4-4, N-34-93-B-c-3-3, N-34-93-C-b-2-2, N-34-93-D-a-1-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Pasichy (wieś) | 0397196 | 1897975 |
| Surały (wieś) | 0397285 | 796705 |
| Grądy-Możdżenie (wieś) | 0397049 | 651960 |
| Kamińskie (wieś) | 0397061 | 384483 |
| Stawiane (wieś) | 0397279 | 150701 |
| Łubiane (wieś) | 0397150 | 96862 |
| Żebrki (wieś) | 0397345 | 92103 |
| Modzele (wieś) | 0409605 | 78428 |
| Grądy-Michały (wieś) | 0397032 | 40831 |
| Kownacin (wieś) | 0397109 | 4256 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-069-117-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-069-117/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-069-117*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-069-117-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
