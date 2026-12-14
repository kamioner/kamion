# tile-podlaskie-070-088-s25 — Podlaskie, pole 106/160

Etap 2, priorytet 106 w kolejce kart (plan.csv nr 480). Zambrów — obrzeże, punkt ADMS_P w podlaskie-071-089. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-070-088'`. Siatka ADR 0203 (-30, -12), EPSG:2180 bbox [715531 570623 717579 572671], kotwica 716555 571647, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2014, gmin 2014011 2014052.
- OSM podlaskie-261108. Odcinki [m] — brak osi w planie, wybierz ulicę lokalną z grafu. Przykładowe ref/way — UNVERIFIED. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 9.6695 km. Liczba budynków wg planu — 261 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-069-088 (karta 24), podlaskie-071-088 (karta 105), podlaskie-070-089 (karta 22). Szwy — W podlaskie-069-088 · E podlaskie-071-088 · S podlaskie-070-087 · N podlaskie-070-089.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-117-A-b-2-3, N-34-117-A-b-2-4, N-34-117-A-b-4-1, N-34-117-A-b-4-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Ośrodek i wsie z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Zambrów (miasto) | 0957637 | 3548910 |
| Sędziwuje (wieś) | 0411217 | 226653 |
| Stare Wądołki (wieś) | 0411230 | 137040 |
| Wądołki-Bućki (wieś) | 0411335 | 281701 |

Tabela typologii — [research/podlasie/zambrow/typologia.csv](../../../../research/podlasie/zambrow/typologia.csv). Płaski dach bloku i pasy ochry na kremowej elewacji (06, 11).

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-070-088-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-070-088/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-070-088*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-070-088-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
