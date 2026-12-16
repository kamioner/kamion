# tile-podlaskie-063-098-s25 — Podlaskie, pole 281/573

Etap 2, priorytet 281 w kolejce kart (plan.csv nr 500). Ośrodek odniesienia wg planu — Łomża. ADR dla zadania — do przydziału przez lidera.

Połączenie 8 od podlaskie-064-099 do podlaskie-066-097. Sprawdź ciągłość drogi na kolejnych szwach.

- Ustaw `$rid = 'podlaskie-063-098'`. Siatka ADR 0203 (-37, -2), EPSG:2180 bbox [701195 591103 703243 593151], kotwica 702219 592127, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2062 2007, gmin 2007022 2062011.
- OSM podlaskie-261108. Odcinki [m] — brak w planie. Przykładowe ref/way — brak w planie. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 18.031 km. Liczba budynków wg planu — 521 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-064-098 (w toku wg mapy), podlaskie-063-099 (karta 280). Szwy — W podlaskie-062-098 · E podlaskie-064-098 · S podlaskie-063-097 · N podlaskie-063-099.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-105-C-a-1-1, N-34-105-C-a-1-2. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Łomża (miasto) | 0957241 | 2874588 |
| Łomżyca-Przedmieście (część miasta) | 0957264 | 860636 |
| Łochtynowo (wieś) | 0400828 | 801456 |
| Jarnuty (wieś) | 0400716 | 408536 |
| Dłużniewo (wieś) | 0400640 | 79965 |
| Janowo (wieś) | 0400700 | 25903 |
| Kraska (część miasta) | 0957258 | 5081 |
| Konarzyce (wieś) | 0400780 | 3856 |

Tabela typologii — [research/podlasie/miasteczka/README.md](../../../../research/podlasie/miasteczka/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-063-098-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-063-098/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-063-098*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-063-098-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
