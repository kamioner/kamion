# tile-podlaskie-100-077-s25 — Podlaskie, pole 46/80

Etap 1, priorytet 46 w kolejce kart (plan.csv nr 86). Przedłuż S19 od podlaskie-101-077. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-100-077'`. Siatka ADR 0203 (0, -23), EPSG:2180 bbox [776971 548095 779019 550143], kotwica 777995 549119, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2003, gmin 2003032.
- OSM podlaskie-261108, przecięcia S19 na szwie wejściowym E N [m] 779019.0 548843.9 / 779019.0 548906.9. Odcinki [m] S19=1598.5. Przykładowe ref/way S19/824170714 S19/1030010131. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 9.1707 km. Liczba budynków wg planu — 97 (OSM). Pomiar BDOT10k w granicach województwa daje 90 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-101-077. Szwy — W podlaskie-099-077 · E podlaskie-101-077 · S podlaskie-100-076 · N podlaskie-100-078.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-119-C-c-2-2, N-34-119-C-c-2-4, N-34-119-C-d-1-1, N-34-119-C-d-1-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Pietrzykowo-Gołąbki (wieś) | 0023722 | poza osią | 87 |
| Piliki (wieś) | 0023745 | 1598.5 m | 0 |
| Szastały (wieś) | 0023923 | poza osią | 3 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — brak trafień, zweryfikuj w danych źródłowych. Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-100-077-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-100-077/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-100-077*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-100-077-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
