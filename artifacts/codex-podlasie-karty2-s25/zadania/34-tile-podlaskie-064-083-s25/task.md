# tile-podlaskie-064-083-s25 — Podlaskie, pole 34/80

Etap 1, priorytet 34 w kolejce kart (plan.csv nr 339). Przedłuż S8 od podlaskie-064-084. Uzupełnij dane za granicą województwa. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-064-083'`. Siatka ADR 0203 (-36, -17), EPSG:2180 bbox [703243 560383 705291 562431], kotwica 704267 561407, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2014, gmin 2014042.
- OSM podlaskie-261108, przecięcia S8 na szwie wejściowym E N [m] 705147.5 562431.0 / 705172.9 562431.0. Odcinki [m] S8=5608.6. Przykładowe ref/way S8/508942881 S8/311311937 S8/537816904. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 12.1584 km. Liczba budynków wg planu — 55 (OSM). Pomiar BDOT10k w granicach województwa daje 6 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-064-084. Szwy — W podlaskie-063-083 · E podlaskie-065-083 · S podlaskie-064-082 · N podlaskie-064-084.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-117-A-c-1-3, N-34-117-A-c-1-4, N-34-117-A-c-3-1, N-34-117-A-c-3-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S8 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Rynołty (wieś) | 0407977 | poza osią | 6 |
| Wyszomierz Wielki (wieś) | 0408050 | 3281.9 m | 0 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — przystanek  (703251 560405). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-064-083-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-064-083/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-064-083*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-064-083-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
