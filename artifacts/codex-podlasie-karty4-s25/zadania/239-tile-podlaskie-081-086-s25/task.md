# tile-podlaskie-081-086-s25 — Podlaskie, pole 239/260

Etap 2, priorytet 239 w kolejce kart (plan.csv nr 473). Ośrodek odniesienia wg planu — Wysokie Mazowieckie. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-081-086'`. Siatka ADR 0203 (-19, -14), EPSG:2180 bbox [738059 566527 740107 568575], kotwica 739083 567551, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2013, gmin 2013011 2013102.
- OSM podlaskie-261108. Odcinki [m] — DW678=980.4. Przykładowe ref/way — DW678/435891410 DW678/1568918577 DW678/1459533988. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 6.4079 km. Liczba budynków wg planu — 78 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-080-086 (karta 128), podlaskie-081-085 (karta 238). Szwy — W podlaskie-080-086 · E podlaskie-082-086 · S podlaskie-081-085 · N podlaskie-081-087.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-118-A-a-3-4, N-34-118-A-a-4-3, N-34-118-A-c-1-2, N-34-118-A-c-2-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Brzóski-Markowizna (wieś) | 0410235 | 1422426 |
| Brzóski-Falki (wieś) | 0410212 | 1355576 |
| Brzóski-Gromki (wieś) | 0410229 | 556364 |
| Brzóski Stare (wieś) | 0410577 | 410706 |
| Brzóski-Tatary (wieś) | 0410241 | 331840 |
| Brzóski Brzezińskie (wieś) | 0410206 | 64767 |
| Wysokie Mazowieckie (miasto) | 0957620 | 50880 |
| Brok (wieś) | 0410198 | 1745 |

Tabela typologii — [research/podlasie/wysokie-mazowieckie/typologia.csv](../../../../research/podlasie/wysokie-mazowieckie/typologia.csv). Porównaj linię frontów, odstępy między zjazdami i układ zabudowy za pierwszym rzędem domów.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-081-086-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-081-086/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-081-086*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-081-086-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
