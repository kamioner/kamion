# tile-podlaskie-075-124-s25 — Podlaskie, pole 249/260

Etap 2, priorytet 249 w kolejce kart (plan.csv nr 486). Ośrodek odniesienia wg planu — Grajewo. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-075-124'`. Siatka ADR 0203 (-25, 24), EPSG:2180 bbox [725771 644351 727819 646399], kotwica 726795 645375, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2004, gmin 2004011 2004022.
- OSM podlaskie-261108. Odcinki [m] — DW665=724.9. Przykładowe ref/way — DW665/173869973 DW665/337095726 DW665/1154350330. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 3.9885 km. Liczba budynków wg planu — 1 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-076-124 (karta 109), podlaskie-075-125 (karta 108). Szwy — W podlaskie-074-124 · E podlaskie-076-124 · S podlaskie-075-123 · N podlaskie-075-125.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-93-B-b-1-4, N-34-93-B-b-2-3, N-34-93-B-b-3-2, N-34-93-B-b-4-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Grajewo (miasto) | 0957376 | 1863238 |
| Wojewodzin (wieś) | 0397865 | 1563105 |
| Popowo (wieś) | 0397730 | 767961 |

Tabela typologii — [research/podlasie/grajewo/typologia.csv](../../../../research/podlasie/grajewo/typologia.csv). Porównaj linię frontów, odstępy między zjazdami i układ zabudowy za pierwszym rzędem domów.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-075-124-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-075-124/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-075-124*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-075-124-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
