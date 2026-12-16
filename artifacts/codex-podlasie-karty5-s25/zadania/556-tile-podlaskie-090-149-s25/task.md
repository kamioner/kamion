# tile-podlaskie-090-149-s25 — Podlaskie, pole 556/573

Etap 2, priorytet 556 w kolejce kart (plan.csv nr 518). Ośrodek odniesienia wg planu — Suwałki. ADR dla zadania — do przydziału przez lidera.

Sprawdź dojazd do centrum lub strefy i możliwość zawracania zestawu.

- Ustaw `$rid = 'podlaskie-090-149'`. Siatka ADR 0203 (-10, 49), EPSG:2180 bbox [756491 695551 758539 697599], kotwica 757515 696575, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2063, gmin 2063011.
- OSM podlaskie-261108. Odcinki [m] — DW655=2807.5 DW662=2885.5. Przykładowe ref/way — DW662/365070597 DW655/523390552 DW662/262790348. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 31.7997 km. Liczba budynków wg planu — 559 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-089-149 (karta 354), podlaskie-090-148 (karta 555), podlaskie-090-150 (w toku wg mapy). Szwy — W podlaskie-089-149 · E podlaskie-091-149 · S podlaskie-090-148 · N podlaskie-090-150.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-70-D-d-1-2, N-34-70-D-d-1-4, N-34-70-D-d-2-1, N-34-70-D-d-2-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Suwałki (miasto) | 0977456 | 4194304 |
| Papiernia (część miasta) | 0977500 | 2893014 |

Tabela typologii — [research/podlasie/miasteczka/README.md](../../../../research/podlasie/miasteczka/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-090-149-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-090-149/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-090-149*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-090-149-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
