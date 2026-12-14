# tile-podlaskie-110-113-s25 — Podlaskie, pole 113/160

Etap 2, priorytet 113 w kolejce kart (plan.csv nr 458). Sokółka — obrzeże, punkt ADMS_P w podlaskie-111-114. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-110-113'`. Siatka ADR 0203 (10, 13), EPSG:2180 bbox [797451 621823 799499 623871], kotwica 798475 622847, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2011, gmin 2011083.
- OSM podlaskie-261108. Odcinki [m] — brak osi w planie, wybierz ulicę lokalną z grafu. Przykładowe ref/way — UNVERIFIED. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 6.0677 km. Liczba budynków wg planu — 208 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — dk19-sokolka-19, podlaskie-111-113 (karta 112), dk19-sokolka-21. Szwy — W dk19-sokolka-19 · E podlaskie-111-113 · S podlaskie-110-112 · N dk19-sokolka-21.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-95-D-d-2-2, N-34-95-D-d-2-4, N-34-96-C-c-1-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Ośrodek i wsie z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Sokółka (miasto) | 0923443 | 1990790 |
| Kurowszczyzna (wieś) | 0040241 | 97572 |
| Słojniki (wieś) | 0040531 | 1342688 |
| Wojnachy (wieś) | 0040749 | 763254 |

Tabela typologii — [research/podlasie/sokolka/typology.csv](../../../../research/podlasie/sokolka/typology.csv). Szarobeżowe lub czerwone drewno, rozróżnij front szczytowy i kalenicowy (191–192).

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-110-113-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-110-113/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-110-113*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-110-113-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
