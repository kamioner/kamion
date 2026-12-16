# tile-podlaskie-103-150-s25 — Podlaskie, pole 376/573

Etap 1, priorytet 376 w kolejce kart (plan.csv nr 416). Ośrodek odniesienia wg planu — brak w planie. ADR dla zadania — do przydziału przez lidera.

Połączenie 15 od podlaskie-093-138 do podlaskie-103-151. Sprawdź ciągłość drogi na kolejnych szwach.

- Ustaw `$rid = 'podlaskie-103-150'`. Siatka ADR 0203 (3, 50), EPSG:2180 bbox [783115 697599 785163 699647], kotwica 784139 698623, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2009, gmin 2009022 2009052.
- OSM podlaskie-261108. Odcinki [m] — DK16=211.4 DW663=2227.4. Przykładowe ref/way — DW663/720453212 DK16/1417424825 DW663/451968628. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 8.3269 km. Liczba budynków wg planu — 115 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-103-149 (karta 375), podlaskie-103-151 (Data/Regions). Szwy — W podlaskie-102-150 · E podlaskie-104-150 · S podlaskie-103-149 · N podlaskie-103-151.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-71-D-c-2-1, N-34-71-D-c-2-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Posejanka (wieś) | 0768273 | 1673447 |
| Konstantynówka (wieś) | 0757571 | 1468471 |
| Iwanówka (wieś) | 0757559 | 834173 |
| Olszanka (część wsi) | 1011997 | 460922 |
| Pomorzanka (część wsi) | 1012057 | 430016 |
| Nikolsk (część wsi) | 1011431 | 374712 |
| Łejmelowizna (część wsi) | 1011419 | 299630 |
| Posejny (wieś) | 0768280 | 190778 |
| Lasanka-Morgi (część wsi) | 1011394 | 34372 |
| Pomorze (wieś) | 0757660 | 14251 |
| Grudziewszczyzna (wieś) | 0768020 | 13184 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-103-150-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-103-150/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-103-150*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-103-150-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
