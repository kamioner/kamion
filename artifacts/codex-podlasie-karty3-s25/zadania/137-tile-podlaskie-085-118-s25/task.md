# tile-podlaskie-085-118-s25 — Podlaskie, pole 137/160

Etap 2, priorytet 137 w kolejce kart (plan.csv nr 2450). Goniądz — obrzeże, punkt ADMS_P w dw670-02. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-085-118'`. Siatka ADR 0203 (-15, 18), EPSG:2180 bbox [746251 632063 748299 634111], kotwica 747275 633087, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2008, gmin 2008013.
- OSM podlaskie-261108. Odcinki [m] — brak osi w planie, wybierz ulicę lokalną z grafu. Przykładowe ref/way — UNVERIFIED. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 2.7336 km. Liczba budynków wg planu — 6 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — dw670-04, dw670-02. Szwy — W podlaskie-084-118 · E dw670-04 · S dw670-02 · N podlaskie-085-119.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-94-A-d-4-3, N-34-94-A-d-4-4, N-34-94-C-b-2-1, N-34-94-C-b-2-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Ośrodek i wsie z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Goniądz (miasto) | 0957360 | 200103 |
| Budne (wieś) | 0396624 | 199 |
| Dawidowizna (wieś) | 0396660 | 12634 |
| Wólka Piaseczna (wieś) | 0396883 | 3981368 |

Tabela typologii — [research/podlasie/miasteczka/goniadz/typologia.csv](../../../../research/podlasie/miasteczka/goniadz/typologia.csv). Pierzeja za wysokimi drzewami (01) jako odniesienie dla centrum na sąsiednim kaflu. Sprawdź zasięg zabudowy na obrzeżu.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-085-118-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-085-118/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-085-118*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-085-118-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
