# tile-podlaskie-086-143-s25 — Podlaskie, pole 345/573

Etap 1, priorytet 345 w kolejce kart (plan.csv nr 397). Ośrodek odniesienia wg planu — brak w planie. ADR dla zadania — do przydziału przez lidera.

Połączenie 14 od podlaskie-091-138 do podlaskie-089-150. Sprawdź ciągłość drogi na kolejnych szwach.

- Ustaw `$rid = 'podlaskie-086-143'`. Siatka ADR 0203 (-14, 43), EPSG:2180 bbox [748299 683263 750347 685311], kotwica 749323 684287, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2012, gmin 2012052.
- OSM podlaskie-261108. Odcinki [m] — DK8=2852.3 S61=37.9. Przykładowe ref/way — DK8/221972703 DK8/308195763 DK8/221972719. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 17.7117 km. Liczba budynków wg planu — 119 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-086-142 (karta 344). Szwy — W podlaskie-085-143 · E podlaskie-087-143 · S podlaskie-086-142 · N podlaskie-086-144.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-82-B-a-1-4, N-34-82-B-a-2-3, N-34-82-B-a-3-2, N-34-82-B-a-4-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Szkocja (wieś) | 0766707 | 1797512 |
| Sucha Wieś (wieś) | 0766682 | 1321174 |
| Planta (wieś) | 0766593 | 633501 |
| Dowspuda (osada) | 0766713 | 243462 |
| Wronowo (wieś) | 0766765 | 198655 |
| Podwronowo (część wsi) | 1013690 | 34156 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-086-143-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-086-143/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-086-143*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-086-143-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
