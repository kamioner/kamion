# tile-podlaskie-097-118-s25 — Podlaskie, pole 78/80

Etap 1, priorytet 78 w kolejce kart (plan.csv nr 53). Przedłuż DK8 od podlaskie-097-117. Zweryfikuj przejścia przez miejscowości i wloty dróg lokalnych. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-097-118'`. Siatka ADR 0203 (-3, 18), EPSG:2180 bbox [770827 632063 772875 634111], kotwica 771851 633087, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2011, gmin 2011032.
- OSM podlaskie-261108, przecięcia DK8 na szwie wejściowym E N [m] 772026.4 632063.0. Odcinki [m] DK8=2060.2. Przykładowe ref/way DK8/614503163 DK8/1442022041 DK8/1442022040. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 7.9193 km. Liczba budynków wg planu — 187 (BDOT10k). Pomiar BDOT10k w granicach województwa daje 187 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-097-117. Szwy — W podlaskie-096-118 · E podlaskie-098-118 · S podlaskie-097-117 · N podlaskie-097-119.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-095-A-c-4-3, N-34-095-A-c-4-4, N-34-095-C-a-2-1, N-34-095-C-a-2-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | DK8 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Skindzierz (wieś) | 0032425 | 851.4 m | 86 |
| Wysokie (wieś) | 0032508 | 964.1 m | 79 |
| Zagórze (wieś) | 0032537 | 244.7 m | 22 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — brak trafień, zweryfikuj w danych źródłowych. Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-097-118-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-097-118/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-097-118*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-097-118-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
