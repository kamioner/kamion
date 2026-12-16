# tile-podlaskie-059-113-s25 — Podlaskie, pole 552/573

Etap 2, priorytet 552 w kolejce kart (plan.csv nr 514). Ośrodek odniesienia wg planu — Kolno. ADR dla zadania — do przydziału przez lidera.

Sprawdź dojazd do centrum lub strefy i możliwość zawracania zestawu.

- Ustaw `$rid = 'podlaskie-059-113'`. Siatka ADR 0203 (-41, 13), EPSG:2180 bbox [693003 621823 695051 623871], kotwica 694027 622847, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2006, gmin 2006011 2006032.
- OSM podlaskie-261108. Odcinki [m] — brak w planie. Przykładowe ref/way — brak w planie. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 12.1134 km. Liczba budynków wg planu — 97 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-058-113 (karta 484), podlaskie-060-113 (karta 551), podlaskie-059-112 (Data/Regions). Szwy — W podlaskie-058-113 · E podlaskie-060-113 · S podlaskie-059-112 · N podlaskie-059-114.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-92-D-b-3-2, N-34-92-D-b-3-3, N-34-92-D-b-3-4, N-34-92-D-b-4-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Kolno (miasto) | 0957420 | 1414464 |
| Czerwone (wieś) | 0399410 | 1303288 |
| Bialiki (wieś) | 0399344 | 537377 |
| Rupin (wieś) | 0399746 | 504718 |
| Stary Gromadzyn (wieś) | 0399781 | 420591 |
| Górskie (wieś) | 0399479 | 13867 |

Tabela typologii — [research/podlasie/miasteczka/README.md](../../../../research/podlasie/miasteczka/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-059-113-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-059-113/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-059-113*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-059-113-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
