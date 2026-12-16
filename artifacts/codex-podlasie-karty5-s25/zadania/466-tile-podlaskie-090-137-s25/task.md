# tile-podlaskie-090-137-s25 — Podlaskie, pole 466/573

Etap 1, priorytet 466 w kolejce kart (plan.csv nr 314). Ośrodek odniesienia wg planu — Augustów. ADR dla zadania — do przydziału przez lidera.

Sprawdź włączenia do osi S/DK i ciągłość dojazdów lokalnych.

- Ustaw `$rid = 'podlaskie-090-137'`. Siatka ADR 0203 (-10, 37), EPSG:2180 bbox [756491 670975 758539 673023], kotwica 757515 671999, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2001, gmin 2001011 2001022.
- OSM podlaskie-261108. Odcinki [m] — DK16=315.0 DK8=1326.4. Przykładowe ref/way — DK8/308195760 DK16/270087968. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 15.0734 km. Liczba budynków wg planu — 104 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-091-137 (Data/Regions), podlaskie-090-136 (karta 453), podlaskie-090-138 (karta 336). Szwy — W podlaskie-089-137 · E podlaskie-091-137 · S podlaskie-090-136 · N podlaskie-090-138.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-82-B-d-3-1, N-34-82-B-d-3-2, N-34-82-B-d-3-3, N-34-82-B-d-3-4. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Augustów (miasto) | 0977539 | 3520741 |
| Wójtowskie Włóki (część miasta) | 0977611 | 3455600 |
| Żarnowo Drugie (wieś) | 0753194 | 375014 |
| Borowa Droga (część wsi) | 1010532 | 365432 |
| Żarnowo Pierwsze (wieś) | 0753202 | 298549 |
| Borowa Droga (część wsi) | 1010549 | 297753 |
| Kolonia Augustowska (część miasta) | 0977568 | 43460 |
| Rezowa Droga (część wsi) | 1010733 | 797 |

Tabela typologii — [research/podlasie/miasteczka/README.md](../../../../research/podlasie/miasteczka/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-090-137-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-090-137/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-090-137*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-090-137-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
