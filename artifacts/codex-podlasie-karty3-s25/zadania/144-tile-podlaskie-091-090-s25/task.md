# tile-podlaskie-091-090-s25 — Podlaskie, pole 144/160

Etap 2, priorytet 144 w kolejce kart (plan.csv nr 586). Łapy — obrzeże, punkt ADMS_P w podlaskie-091-091. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-091-090'`. Siatka ADR 0203 (-9, -10), EPSG:2180 bbox [758539 574719 760587 576767], kotwica 759563 575743, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2002, gmin 2002063.
- OSM podlaskie-261108. Odcinki [m] — DW681=2168.4 DW682=1634.2. Przykładowe ref/way — DW682/267796235 DW681/87573952 DW682/267796264. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 42.8948 km. Liczba budynków wg planu — 1496 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-091-091 (karta 143). Szwy — W podlaskie-090-090 · E podlaskie-092-090 · S podlaskie-091-089 · N podlaskie-091-091.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-118-B-a-2-2, N-34-118-B-a-2-4, N-34-118-B-b-1-1, N-34-118-B-b-1-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Ośrodek i wsie z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Łapy (miasto) | 0923271 | 3262875 |
| Łapy-Dębowina (wieś) | 0033710 | 113023 |
| Łapy-Łynki (wieś) | 0033784 | 333999 |
| Łapy-Szołajdy (wieś) | 0033815 | 370009 |
| Płonka Kościelna (wieś) | 0033873 | 114398 |

Tabela typologii — [research/podlasie/miasteczka/lapy/typologia.csv](../../../../research/podlasie/miasteczka/lapy/typologia.csv). Usługi po obu stronach ulicy i dwuramienne latarnie (01).

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-091-090-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-091-090/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-091-090*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-091-090-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
