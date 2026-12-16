# tile-podlaskie-078-102-s25 — Podlaskie, pole 203/260

Etap 1, priorytet 203 w kolejce kart (plan.csv nr 79). Największe przecięcie ADMS_A — Giełczyn. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-078-102'`. Siatka ADR 0203 (-22, 2), EPSG:2180 bbox [731915 599295 733963 601343], kotwica 732939 600319, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2008 2002 2007, gmin 2002152 2007082 2008072.
- OSM podlaskie-261108. Odcinki [m] — DK64=996.4. Przykładowe ref/way — DK64/97516361. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 3.2124 km. Liczba budynków wg planu — 53 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-079-102 (karta 196), podlaskie-078-101 (karta 199). Szwy — W podlaskie-077-102 · E podlaskie-079-102 · S podlaskie-078-101 · N podlaskie-078-103.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-105-B-d-2-4, N-34-105-B-d-4-2, N-34-106-A-c-1-3, N-34-106-A-c-3-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Giełczyn (wieś) | 0408882 | 1653144 |
| Brzeziny (wieś) | 0408830 | 1015695 |
| Strękowa Góra (wieś) | 0412100 | 565185 |
| Góra Strękowa (wieś) | 0411950 | 508919 |
| Włochówka (wieś) | 0410146 | 269722 |
| Sulin-Strumiłowo (część wsi) | 0410152 | 269722 |
| Kurpiki (wieś) | 0411996 | 181640 |
| Zajeziorne (część wsi) | 0991611 | 47894 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Porównaj linię frontów, odstępy między zjazdami i układ zabudowy za pierwszym rzędem domów.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-078-102-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-078-102/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-078-102*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-078-102-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
