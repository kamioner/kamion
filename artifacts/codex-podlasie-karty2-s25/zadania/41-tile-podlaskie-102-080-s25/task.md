# tile-podlaskie-102-080-s25 — Podlaskie, pole 41/80

Etap 1, priorytet 41 w kolejce kart (plan.csv nr 64). Przedłuż S19 od podlaskie-102-081. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-102-080'`. Siatka ADR 0203 (2, -20), EPSG:2180 bbox [781067 554239 783115 556287], kotwica 782091 555263, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2003, gmin 2003011 2003032.
- OSM podlaskie-261108, przecięcia S19 na szwie wejściowym E N [m] 781323.2 556287.0 / 781336.7 556287.0. Odcinki [m] DW684=77.0 S19=1440.5. Przykładowe ref/way S19/1446120699 S19/1446748674 S19/1446748684. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 23.9748 km. Liczba budynków wg planu — 845 (OSM). Pomiar BDOT10k w granicach województwa daje 867 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-102-081. Szwy — W podlaskie-101-080 · E podlaskie-103-080 · S podlaskie-102-079 · N podlaskie-102-081.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-119-C-b-1-4, N-34-119-C-b-2-3, N-34-119-C-b-3-2, N-34-119-C-b-4-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Bielsk Podlaski (miasto) | 0922685 | 541.3 m | 859 |
| Proniewicze (wieś) | 0023797 | 899.3 m | 8 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — przystanek  (782154 554412), przystanek  (782357 554500), przystanek  (782403 554522), przystanek  (782729 554442), przystanek  (782866 554456). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-102-080-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-102-080/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-102-080*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-102-080-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
