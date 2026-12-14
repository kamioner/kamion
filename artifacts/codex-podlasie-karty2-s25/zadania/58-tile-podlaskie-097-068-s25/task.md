# tile-podlaskie-097-068-s25 — Podlaskie, pole 58/80

Etap 1, priorytet 58 w kolejce kart (plan.csv nr 192). Przedłuż S19 od podlaskie-097-069. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-097-068'`. Siatka ADR 0203 (-3, -32), EPSG:2180 bbox [770827 529663 772875 531711], kotwica 771851 530687, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2003 2010, gmin 2003042 2010032 2010062.
- OSM podlaskie-261108, przecięcia S19 na szwie wejściowym E N [m] 772100.5 531711.0 / 772118.5 531711.0. Odcinki [m] S19=3317.7. Przykładowe ref/way S19/1029989103 S19/1029987182. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 10.5789 km. Liczba budynków wg planu — 42 (OSM). Pomiar BDOT10k w granicach województwa daje 37 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-097-069. Szwy — W podlaskie-096-068 · E podlaskie-098-068 · S podlaskie-097-067 · N podlaskie-097-069.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-130-B-b-4-4, N-34-130-B-d-2-2, N-34-131-A-a-3-3, N-34-131-A-c-1-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Lubiejki (wieś) | 0035300 | poza osią | 13 |
| Wygonowo (wieś) | 0024450 | 3317.7 m | 24 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — brak trafień, zweryfikuj w danych źródłowych. Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-097-068-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-097-068/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-097-068*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-097-068-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
