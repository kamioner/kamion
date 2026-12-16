# tile-podlaskie-092-077-s25 — Podlaskie, pole 223/260

Etap 1, priorytet 223 w kolejce kart (plan.csv nr 104). Największe przecięcie ADMS_A — Brańsk. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-092-077'`. Siatka ADR 0203 (-8, -23), EPSG:2180 bbox [760587 548095 762635 550143], kotwica 761611 549119, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2003, gmin 2003021 2003052.
- OSM podlaskie-261108. Odcinki [m] — DK66=2257.7. Przykładowe ref/way — DK66/221208995 DK66/221221765 DK66/70398868. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 8.7054 km. Liczba budynków wg planu — 72 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-091-077 (karta 130), podlaskie-093-077 (karta 220). Szwy — W podlaskie-091-077 · E podlaskie-093-077 · S podlaskie-092-076 · N podlaskie-092-078.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-118-D-a-4-4, N-34-118-D-b-3-3, N-34-118-D-c-2-2, N-34-118-D-d-1-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Brańsk (miasto) | 0922745 | 2362203 |
| Kiersnówek (wieś) | 0024650 | 1748945 |
| Otapy (kolonia) | 0024673 | 68388 |
| Kalnica (wieś) | 0024638 | 67788 |
| Praczki (część miasta) | 0922797 | 22768 |
| Popławy (wieś) | 0024905 | 15368 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Porównaj linię frontów, odstępy między zjazdami i układ zabudowy za pierwszym rzędem domów.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-092-077-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-092-077/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-092-077*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-092-077-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
