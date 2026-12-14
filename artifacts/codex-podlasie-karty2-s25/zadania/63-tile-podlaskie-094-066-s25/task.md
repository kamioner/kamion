# tile-podlaskie-094-066-s25 — Podlaskie, pole 63/80

Etap 1, priorytet 63 w kolejce kart (plan.csv nr 225). Przedłuż S19 od podlaskie-095-066. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-094-066'`. Siatka ADR 0203 (-6, -34), EPSG:2180 bbox [764683 525567 766731 527615], kotwica 765707 526591, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2010, gmin 2010032.
- OSM podlaskie-261108, przecięcia S19 na szwie wejściowym E N [m] 766731.0 527054.4 / 766731.0 527079.5. Odcinki [m] DK19=2087.5 S19=2333.2. Przykładowe ref/way DK19/311317147 S19/1029992633 S19/1029992631. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 5.3465 km. Liczba budynków wg planu — 3 (OSM). Pomiar BDOT10k w granicach województwa daje 3 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-095-066. Szwy — W podlaskie-093-066 · E podlaskie-095-066 · S podlaskie-094-065 · N podlaskie-094-067.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-130-B-d-1-3, N-34-130-B-d-1-4, N-34-130-B-d-3-1, N-34-130-B-d-3-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Żurobice (wieś) | 0028406 | 3605.8 m | 0 |
| Żurobice-Bagno (osada leśna) | 0028429 | poza osią | 3 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — brak trafień, zweryfikuj w danych źródłowych. Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-094-066-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-094-066/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-094-066*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-094-066-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
