# tile-podlaskie-113-119-s25 — Podlaskie, pole 209/260

Etap 1, priorytet 209 w kolejce kart (plan.csv nr 89). Największe przecięcie ADMS_A — Cimanie. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-113-119'`. Siatka ADR 0203 (13, 19), EPSG:2180 bbox [803595 634111 805643 636159], kotwica 804619 635135, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2011, gmin 2011052.
- OSM podlaskie-261108. Odcinki [m] — S19=595.8. Przykładowe ref/way — S19/1455585415 S19/778000228. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 5.3524 km. Liczba budynków wg planu — 77 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-113-118 (karta 206). Szwy — W podlaskie-112-119 · E podlaskie-114-119 · S podlaskie-113-118 · N podlaskie-113-120.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-96-A-c-4-3, N-34-96-A-c-4-4, N-34-96-C-a-2-1, N-34-96-C-a-2-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Cimanie (wieś) | 0033169 | 1711576 |
| Wołkusze (wieś) | 0033519 | 1224531 |
| Łosośna Wielka (wieś) | 0033330 | 802062 |
| Wojnowce (wieś) | 0033494 | 297088 |
| Auls (kolonia) | 0033502 | 285370 |
| Kruglany (wieś) | 0033264 | 148505 |
| Chreptowce (wieś) | 0033130 | 8159 |
| Mieleszkowce Pawłowickie (wieś) | 0033353 | 2383 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Porównaj linię frontów, odstępy między zjazdami i układ zabudowy za pierwszym rzędem domów.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-113-119-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-113-119/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-113-119*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-113-119-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
