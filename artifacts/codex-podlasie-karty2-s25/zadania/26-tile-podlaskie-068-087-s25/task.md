# tile-podlaskie-068-087-s25 — Podlaskie, pole 26/80

Etap 1, priorytet 26 w kolejce kart (plan.csv nr 227). Przedłuż S8 od podlaskie-069-087. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-068-087'`. Siatka ADR 0203 (-32, -13), EPSG:2180 bbox [711435 568575 713483 570623], kotwica 712459 569599, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2014, gmin 2014042 2014052.
- OSM podlaskie-261108, przecięcia S8 na szwie wejściowym E N [m] 713483.0 569938.2 / 713483.0 569967.1. Odcinki [m] S8=4956.3. Przykładowe ref/way S8/688445398 S8/311315015 S8/311315017. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 17.0485 km. Liczba budynków wg planu — 212 (BDOT10k). Pomiar BDOT10k w granicach województwa daje 212 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-069-087. Szwy — W podlaskie-067-087 · E podlaskie-069-087 · S podlaskie-068-086 · N podlaskie-068-088.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-117-A-b-1-3, N-34-117-A-b-1-4, N-34-117-A-b-3-1, N-34-117-A-b-3-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S8 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Krajewo-Korytki (wieś) | 0411000 | 320.2 m | 0 |
| Krajewo-Łętowo (wieś) | 0411016 | 933.7 m | 68 |
| Ostrożne (wieś) | 0407902 | 3702.3 m | 144 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — przystanek  (712458 568985). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-068-087-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-068-087/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-068-087*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-068-087-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
