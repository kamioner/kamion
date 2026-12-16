# tile-podlaskie-107-072-s25 — Podlaskie, pole 289/573

Etap 1, priorytet 289 w kolejce kart (plan.csv nr 160). Ośrodek odniesienia wg planu — brak w planie. ADR dla zadania — do przydziału przez lidera.

Połączenie 9 od podlaskie-107-069 do podlaskie-104-075. Sprawdź ciągłość drogi na kolejnych szwach.

- Ustaw `$rid = 'podlaskie-107-072'`. Siatka ADR 0203 (7, -28), EPSG:2180 bbox [791307 537855 793355 539903], kotwica 792331 538879, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2005 2003, gmin 2003062 2005073.
- OSM podlaskie-261108. Odcinki [m] — DK66=1152.0. Przykładowe ref/way — DK66/60105327. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 6.7834 km. Liczba budynków wg planu — 191 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-107-071 (karta 288). Szwy — W podlaskie-106-072 · E podlaskie-108-072 · S podlaskie-107-071 · N podlaskie-107-073.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-131-B-a-1-2, N-34-131-B-a-1-4, N-34-131-B-a-2-1, N-34-131-B-a-2-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Zaleszany (wieś) | 0031911 | 2385032 |
| Saki (wieś) | 0031791 | 1106649 |
| Toporki (wieś) | 0031905 | 382332 |
| Za Bagnem (część wsi) | 0031874 | 326686 |
| Malinniki (wieś) | 0038190 | 320292 |
| Na Zagruszce (część wsi) | 0031839 | 16239 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-107-072-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-107-072/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-107-072*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-107-072-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
