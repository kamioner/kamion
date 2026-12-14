# tile-podlaskie-064-099-s25 — Podlaskie, pole 82/160

Etap 2, priorytet 82 w kolejce kart (plan.csv nr 493). Łomża — obrzeże, punkt ADMS_P w podlaskie-065-099. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-064-099'`. Siatka ADR 0203 (-36, -1), EPSG:2180 bbox [703243 593151 705291 595199], kotwica 704267 594175, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2062, gmin 2062011.
- OSM podlaskie-261108. Odcinki [m] — DW645=3476.5 DW677=2325.8. Przykładowe ref/way — DW645/173655046 DW645/354331357 DW677/13774078. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 70.579 km. Liczba budynków wg planu — 4346 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-065-099 (karta 81). Szwy — W podlaskie-063-099 · E podlaskie-065-099 · S podlaskie-064-098 · N podlaskie-064-100.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-105-A-c-3-4, N-34-105-A-c-4-3, N-34-105-C-a-1-2, N-34-105-C-a-2-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Ośrodek i wsie z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Łomża (miasto) | 0957241 | UNVERIFIED |

Tabela typologii — [research/podlasie/lomza/typologia.csv](../../../../research/podlasie/lomza/typologia.csv). Dom z dachem dwuspadowym, jasnym tynkiem i ciemniejszym cokołem (wm11).

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-064-099-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-064-099/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-064-099*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-064-099-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
