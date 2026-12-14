# tile-podlaskie-098-072-s25 — Podlaskie, pole 53/80

Etap 1, priorytet 53 w kolejce kart (plan.csv nr 155). Przedłuż S19 od podlaskie-099-072. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-098-072'`. Siatka ADR 0203 (-2, -28), EPSG:2180 bbox [772875 537855 774923 539903], kotwica 773899 538879, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2003, gmin 2003042.
- OSM podlaskie-261108, przecięcia S19 na szwie wejściowym E N [m] 774923.0 538487.1 / 774923.0 538528.7. Odcinki [m] DK19=2142.1 S19=1463.2. Przykładowe ref/way DK19/210265290 S19/1029989105 S19/1029987184. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 18.5079 km. Liczba budynków wg planu — 1110 (OSM). Pomiar BDOT10k w granicach województwa daje 1031 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-099-072. Szwy — W podlaskie-097-072 · E podlaskie-099-072 · S podlaskie-098-071 · N podlaskie-098-073.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-131-A-a-1-2, N-34-131-A-a-1-4, N-34-131-A-a-2-1, N-34-131-A-a-2-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Boćki (wieś) | 0024035 | 1463.2 m | 1031 |
| Grabarka (część wsi) | 0024064 | poza osią | 9 |
| Zarzecze (część wsi) | 0024070 | poza osią | 136 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — kult Cerkiew pw. Zaśnięcia Matki Bożej (773351 539292), kult Kościół pw. Świętego Józefa Oblubieńca i Świętego Antoniego Padewskiego (773785 539623). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-098-072-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-098-072/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-098-072*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-098-072-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
