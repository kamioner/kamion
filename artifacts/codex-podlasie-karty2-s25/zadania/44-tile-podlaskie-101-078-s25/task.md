# tile-podlaskie-101-078-s25 — Podlaskie, pole 44/80

Etap 1, priorytet 44 w kolejce kart (plan.csv nr 75). Przedłuż S19 od podlaskie-101-079. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-101-078'`. Siatka ADR 0203 (1, -22), EPSG:2180 bbox [779019 550143 781067 552191], kotwica 780043 551167, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2003, gmin 2003011 2003032.
- OSM podlaskie-261108, przecięcia S19 na szwie wejściowym E N [m] 779529.7 552191.0 / 779545.6 552191.0. Odcinki [m] DK66=3177.1 S19=4147.3. Przykładowe ref/way DK66/122126954 S19/1445365135 S19/1445365137. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 22.59 km. Liczba budynków wg planu — 276 (OSM). Pomiar BDOT10k w granicach województwa daje 267 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-101-079. Szwy — W podlaskie-100-078 · E podlaskie-102-078 · S podlaskie-101-077 · N podlaskie-101-079.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-119-C-b-3-3, N-34-119-C-b-3-4, N-34-119-C-d-1-1, N-34-119-C-d-1-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Augustowo (wieś) | 0023248 | 1595.4 m | 143 |
| Bielsk Podlaski (miasto) | 0922685 | poza osią | 124 |
| Na Brańskiej (kolonia) | 0023254 | 1595.4 m | 143 |
| Piliki (wieś) | 0023745 | 2551.9 m | 0 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — przystanek  (780040 552070), przystanek  (780572 552136), przystanek  (780653 552128), przystanek  (780954 552163). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-101-078-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-101-078/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-101-078*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-101-078-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
