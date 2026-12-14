# tile-podlaskie-099-073-s25 — Podlaskie, pole 51/80

Etap 1, priorytet 51 w kolejce kart (plan.csv nr 146). Przedłuż S19 od podlaskie-099-074. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-099-073'`. Siatka ADR 0203 (-1, -27), EPSG:2180 bbox [774923 539903 776971 541951], kotwica 775947 540927, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2003, gmin 2003042.
- OSM podlaskie-261108, przecięcia S19 na szwie wejściowym E N [m] 775531.8 541951.0 / 775548.6 541951.0. Odcinki [m] DK19=1029.7 S19=4149.6. Przykładowe ref/way S19/1426690827 S19/1426690829 S19/1436016871. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 13.3972 km. Liczba budynków wg planu — 148 (OSM). Pomiar BDOT10k w granicach województwa daje 142 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-099-074. Szwy — W podlaskie-098-073 · E podlaskie-100-073 · S podlaskie-099-072 · N podlaskie-099-074.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-119-C-c-4-3, N-34-119-C-c-4-4, N-34-131-A-a-2-1, N-34-131-A-a-2-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Boćki (wieś) | 0024035 | 2668.4 m | 1 |
| Dziecinne (wieś) | 0024153 | 1225.0 m | 98 |
| Kolonia Boćki (kolonia) | 0024087 | 256.2 m | 43 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — brak trafień, zweryfikuj w danych źródłowych. Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-099-073-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-099-073/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-099-073*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-099-073-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
