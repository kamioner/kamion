# tile-podlaskie-098-069-s25 — Podlaskie, pole 56/80

Etap 1, priorytet 56 w kolejce kart (plan.csv nr 179). Przedłuż S19 od podlaskie-098-070. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-098-069'`. Siatka ADR 0203 (-2, -31), EPSG:2180 bbox [772875 531711 774923 533759], kotwica 773899 532735, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2003, gmin 2003042.
- OSM podlaskie-261108, przecięcia S19 na szwie wejściowym E N [m] 773186.4 533759.0 / 773202.7 533759.0. Odcinki [m] S19=1847.5. Przykładowe ref/way S19/1417885048 S19/1417885050 S19/1029989103. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 4.6704 km. Liczba budynków wg planu — 24 (OSM). Pomiar BDOT10k w granicach województwa daje 21 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-098-070. Szwy — W podlaskie-097-069 · E podlaskie-099-069 · S podlaskie-098-068 · N podlaskie-098-070.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-131-A-a-3-3, N-34-131-A-a-3-4, N-34-131-A-c-1-1, N-34-131-A-c-1-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Wandalin (osada) | 0024383 | poza osią | 20 |
| Wandalinek (kolonia) | 0024414 | 662.0 m | 1 |
| Wygonowo (wieś) | 0024450 | 1185.5 m | 0 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — brak trafień, zweryfikuj w danych źródłowych. Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-098-069-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-098-069/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-098-069*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-098-069-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
