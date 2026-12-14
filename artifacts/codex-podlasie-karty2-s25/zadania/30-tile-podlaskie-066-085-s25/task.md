# tile-podlaskie-066-085-s25 — Podlaskie, pole 30/80

Etap 1, priorytet 30 w kolejce kart (plan.csv nr 286). Przedłuż S8 od podlaskie-067-085. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-066-085'`. Siatka ADR 0203 (-34, -15), EPSG:2180 bbox [707339 564479 709387 566527], kotwica 708363 565503, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2014, gmin 2014042.
- OSM podlaskie-261108, przecięcia S8 na szwie wejściowym E N [m] 709387.0 566147.5 / 709387.0 566175.0. Odcinki [m] S8=4778.3. Przykładowe ref/way S8/532023914 S8/504781880 S8/532023912. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 22.4991 km. Liczba budynków wg planu — 355 (BDOT10k). Pomiar BDOT10k w granicach województwa daje 355 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-067-085. Szwy — W podlaskie-065-085 · E podlaskie-067-085 · S podlaskie-066-084 · N podlaskie-066-086.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-117-A-a-4-3, N-34-117-A-a-4-4, N-34-117-A-c-2-1, N-34-117-A-c-2-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S8 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Nowe Szumowo (kolonia) | 0408043 | 2336.2 m | 12 |
| Szumowo (wieś) | 0408037 | 133.0 m | 343 |
| Żabikowo Prywatne (wieś) | 0408089 | 857.9 m | 0 |
| Żabikowo Rządowe (wieś) | 0408095 | 1451.1 m | 0 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — kult Kaplica pw. Błogosławionego Ojca Honorata Koźmińskiego (707398 565549), przystanek  (707762 565574), przystanek  (707801 565483). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-066-085-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-066-085/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-066-085*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-066-085-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
