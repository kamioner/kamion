# tile-podlaskie-094-061-s25 — Podlaskie, pole 256/260

Etap 2, priorytet 256 w kolejce kart (plan.csv nr 505). Ośrodek odniesienia wg planu — Siemiatycze. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-094-061'`. Siatka ADR 0203 (-6, -39), EPSG:2180 bbox [764683 515327 766731 517375], kotwica 765707 516351, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2010, gmin 2010011 2010092.
- OSM podlaskie-261108. Odcinki [m] — DW693=914.4. Przykładowe ref/way — DW693/31581381. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 7.7325 km. Liczba budynków wg planu — 423 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-093-061 (karta 116). Szwy — W podlaskie-093-061 · E podlaskie-095-061 · S podlaskie-094-060 · N podlaskie-094-062.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-130-D-b-3-1, N-34-130-D-b-3-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Baciki Średnie (wieś) | 0039456 | 2762638 |
| Baciki Bliższe (wieś) | 0039410 | 1066780 |
| Siemiatycze (miasto) | 0923360 | 274368 |
| Słowiczyn (część miasta) | 0923414 | 265087 |
| Dwór (część wsi) | 1012399 | 174736 |
| Zagóra (część wsi) | 1012465 | 91196 |
| Ossolin (wieś) | 0039723 | 90518 |
| Altain (część wsi) | 0039427 | 301 |

Tabela typologii — [research/podlasie/siemiatycze/typologia.csv](../../../../research/podlasie/siemiatycze/typologia.csv). Sprawdź dojazdy do hal, szerokość bram i place manewrowe przy granicy zabudowy.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-094-061-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-094-061/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-094-061*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-094-061-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
