# tile-podlaskie-092-136-s25 — Podlaskie, pole 92/160

Etap 2, priorytet 92 w kolejce kart (plan.csv nr 280). Augustów — obrzeże, punkt ADMS_P w podlaskie-092-137. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-092-136'`. Siatka ADR 0203 (-8, 36), EPSG:2180 bbox [760587 668927 762635 670975], kotwica 761611 669951, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2001, gmin 2001011.
- OSM podlaskie-261108. Odcinki [m] — DK16=2603.9 DK8=848.3 DW664=581.7. Przykładowe ref/way — DK8/70991485 DW664/209239610 DK16/207179578. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 30.4974 km. Liczba budynków wg planu — 1221 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-092-137 (karta 91). Szwy — W podlaskie-091-136 · E podlaskie-093-136 · S podlaskie-092-135 · N podlaskie-092-137.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-82-B-d-4-3, N-34-82-B-d-4-4, N-34-82-D-b-2-1, N-34-82-D-b-2-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Ośrodek i wsie z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Augustów (miasto) | 0977539 | 4194304 |

Tabela typologii — [research/podlasie/augustow/typologia.csv](../../../../research/podlasie/augustow/typologia.csv). Bloki z płaskim dachem, kremowe elewacje i oliwkowe szczyty (17).

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-092-136-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-092-136/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-092-136*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-092-136-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
