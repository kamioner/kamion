# tile-podlaskie-075-125-s25 — Podlaskie, pole 108/160

Etap 2, priorytet 108 w kolejce kart (plan.csv nr 491). Grajewo — obrzeże, punkt ADMS_P w dk65-grajewo-23. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-075-125'`. Siatka ADR 0203 (-25, 25), EPSG:2180 bbox [725771 646399 727819 648447], kotwica 726795 647423, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2004, gmin 2004011 2004022.
- OSM podlaskie-261108. Odcinki [m] — DW665=1939.7. Przykładowe ref/way — DW665/173869973 DW665/205256094 DW665/232505428. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 21.3025 km. Liczba budynków wg planu — 707 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — dk65-grajewo-23. Szwy — W podlaskie-074-125 · E dk65-grajewo-23 · S podlaskie-075-124 · N podlaskie-075-126.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-93-B-b-1-2, N-34-93-B-b-1-4, N-34-93-B-b-2-1, N-34-93-B-b-2-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Ośrodek i wsie z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Grajewo (miasto) | 0957376 | 3323038 |
| Konopki (wieś) | 0397575 | 384446 |
| Konopki-Kolonie (wieś) | 0397581 | 28652 |
| Uścianki (wieś) | 0397842 | 458168 |

Tabela typologii — [research/podlasie/grajewo/typologia.csv](../../../../research/podlasie/grajewo/typologia.csv). Parterowy dom z niskim okapem, dwuspadowym dachem i kremowym tynkiem.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-075-125-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-075-125/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-075-125*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-075-125-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
