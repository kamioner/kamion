# tile-podlaskie-093-059-s25 — Podlaskie, pole 73/80

Etap 1, priorytet 73 w kolejce kart (plan.csv nr 358). Przedłuż DK19 od podlaskie-093-060. Zweryfikuj przejścia przez miejscowości i wloty dróg lokalnych. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-093-059'`. Siatka ADR 0203 (-7, -41), EPSG:2180 bbox [762635 511231 764683 513279], kotwica 763659 512255, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2010, gmin 2010011.
- OSM podlaskie-261108, przecięcia DK19 na szwie wejściowym E N [m] 762831.8 513279.0. Odcinki [m] DK19=2272.5. Przykładowe ref/way DK19/1461515838 DK19/724797716 DK19/724792849. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 23.2559 km. Liczba budynków wg planu — 914 (OSM). Pomiar BDOT10k w granicach województwa daje 984 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-093-060. Szwy — W podlaskie-092-059 · E podlaskie-094-059 · S podlaskie-093-058 · N podlaskie-093-060.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-130-D-a-4-4, N-34-130-D-b-3-3, N-34-130-D-c-2-2, N-34-130-D-d-1-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | DK19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Annopol (część miasta) | 0923377 | poza osią | 93 |
| Siemiatycze (miasto) | 0923360 | 2272.5 m | 984 |
| Łojki (część miasta) | 0923390 | 1468.2 m | 361 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — kult Kaplica DPS (762646 513168), przystanek ul. 11 Listopada - 1 (762848 513239), przystanek ul. 11 Listopada - 1a (762874 513118), przystanek ul. 11 Listopada - 2 (762948 512852), przystanek ul. 11 Listopada - 2 (762969 512806), przystanek ul. 11 Listopada - 3 (763052 512494), przystanek ul. 11 Listopada - 3 (763055 512450), przystanek ul. 11 Listopada - 4 (763127 512147), przystanek ul. 11 Listopada - 4 (763180 511948), przystanek ul. 11 Listopada - 5 (763211 511641), przystanek ul. 11 Listopada - 5 (763216 511676), przystanek ul. Armii Krajowej - 1/Pętla (764418 512665), przystanek ul. Armii Krajowej - 2 (763503 512871), przystanek ul. Armii Krajowej - 2 (763523 512857), przystanek ul. Tadeusza Kościuszki/Piaski (763370 513211), przystanek ul. Tadeusza Kościuszki/Piaski (763377 513154). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-093-059-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-093-059/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-093-059*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-093-059-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
