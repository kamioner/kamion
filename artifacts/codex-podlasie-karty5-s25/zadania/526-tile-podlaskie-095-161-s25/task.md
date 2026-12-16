# tile-podlaskie-095-161-s25 — Podlaskie, pole 526/573

Etap 1, priorytet 526 w kolejce kart (plan.csv nr 445). Ośrodek odniesienia wg planu — brak w planie. ADR dla zadania — do przydziału przez lidera.

Sprawdź włączenia do osi S/DK i ciągłość dojazdów lokalnych.

- Ustaw `$rid = 'podlaskie-095-161'`. Siatka ADR 0203 (-5, 61), EPSG:2180 bbox [766731 720127 768779 722175], kotwica 767755 721151, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2012 2009, gmin 2009042 2012082.
- OSM podlaskie-261108. Odcinki [m] — DW662=2145.4 S61=4184.6. Przykładowe ref/way — DW662/68268441 S61/1124124994 S61/1124124996. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 19.2104 km. Liczba budynków wg planu — 92 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-095-160 (karta 525). Szwy — W podlaskie-094-161 · E podlaskie-096-161 · S podlaskie-095-160 · N podlaskie-095-162.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-71-A-a-2-4, N-34-71-A-a-4-2, N-34-71-A-b-1-3, N-34-71-A-b-3-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Sadzawki (wieś) | 0770442 | 2465424 |
| Andrzejewo (wieś) | 0770034 | 665034 |
| Mikołajówka (wieś) | 0770324 | 467558 |
| Romaniuki (wieś) | 0770420 | 135646 |
| Jeziorki (wieś) | 0770198 | 129127 |
| Podwojponie (wieś) | 0770353 | 125890 |
| Wojponie (wieś) | 0770525 | 96835 |
| Szymanowizna (kolonia) | 0770040 | 90345 |
| Wojciuliszki (wieś) | 0766392 | 12131 |
| Budzisko (wieś) | 0770086 | 6315 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-095-161-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-095-161/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-095-161*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-095-161-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
