# tile-podlaskie-097-122-s25 — Podlaskie, pole 151/160

Etap 2, priorytet 151 w kolejce kart (plan.csv nr 83). Suchowola — obrzeże, punkt ADMS_P w dw670-20. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-097-122'`. Siatka ADR 0203 (-3, 22), EPSG:2180 bbox [770827 640255 772875 642303], kotwica 771851 641279, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2011, gmin 2011093.
- OSM podlaskie-261108. Odcinki [m] — DK8=2056.5. Przykładowe ref/way — DK8/1384179542 DK8/1429476942 DK8/1442034088. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 10.3146 km. Liczba budynków wg planu — 400 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — dw670-20. Szwy — W podlaskie-096-122 · E podlaskie-098-122 · S podlaskie-097-121 · N dw670-20.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-95-A-c-2-1, N-34-95-A-c-2-2, N-34-95-A-c-2-3, N-34-95-A-c-2-4. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Ośrodek i wsie z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Suchowola (miasto) | 0041312 | 4125492 |
| Krzywa (wieś) | 0041080 | 68812 |

Tabela typologii — [research/podlasie/miasteczka/typologia-grupa5.csv](../../../../research/podlasie/miasteczka/typologia-grupa5.csv). suchowola — niska pierzeja z przerwami na wjazdy i przejściem przy skrzyżowaniu (w10 w11)

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-097-122-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-097-122/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-097-122*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-097-122-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
