# tile-podlaskie-078-086-s25 — Podlaskie, pole 279/573

Etap 1, priorytet 279 w kolejce kart (plan.csv nr 139). Ośrodek odniesienia wg planu — Wysokie Mazowieckie. ADR dla zadania — do przydziału przez lidera.

Połączenie 7 od podlaskie-072-087 do podlaskie-079-086. Sprawdź ciągłość drogi na kolejnych szwach.

- Ustaw `$rid = 'podlaskie-078-086'`. Siatka ADR 0203 (-22, -14), EPSG:2180 bbox [731915 566527 733963 568575], kotwica 732939 567551, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2013, gmin 2013011 2013102.
- OSM podlaskie-261108. Odcinki [m] — DK66=2069.2. Przykładowe ref/way — DK66/568774821. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 16.9615 km. Liczba budynków wg planu — 355 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-077-086 (karta 278), podlaskie-079-086 (Data/Regions). Szwy — W podlaskie-077-086 · E podlaskie-079-086 · S podlaskie-078-085 · N podlaskie-078-087.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-117-B-b-4-3, N-34-117-B-b-4-4, N-34-117-B-d-2-1, N-34-117-B-d-2-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Osipy-Zakrzewizna (wieś) | 0410525 | 1333431 |
| Osipy-Wydziory Pierwsze (wieś) | 0410519 | 1101515 |
| Michałki (wieś) | 0410376 | 945351 |
| Osipy-Kolonia (wieś) | 0410471 | 449507 |
| Osipy-Lepertowizna (wieś) | 0410488 | 264308 |
| Osipy-Wandzin (część wsi) | 0410502 | 66312 |
| Osipy-Wydziory Drugie (wieś) | 0410494 | 66312 |
| Wysokie Mazowieckie (miasto) | 0957620 | 19942 |
| Wiśniówek (wieś) | 0410695 | 13938 |

Tabela typologii — [research/podlasie/miasteczka/README.md](../../../../research/podlasie/miasteczka/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-078-086-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-078-086/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-078-086*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-078-086-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
