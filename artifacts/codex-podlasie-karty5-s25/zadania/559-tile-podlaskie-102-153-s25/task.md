# tile-podlaskie-102-153-s25 — Podlaskie, pole 559/573

Etap 2, priorytet 559 w kolejce kart (plan.csv nr 533). Ośrodek odniesienia wg planu — Sejny. ADR dla zadania — do przydziału przez lidera.

Sprawdź dojazd do centrum lub strefy i możliwość zawracania zestawu.

- Ustaw `$rid = 'podlaskie-102-153'`. Siatka ADR 0203 (2, 53), EPSG:2180 bbox [781067 703743 783115 705791], kotwica 782091 704767, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2009, gmin 2009011 2009052.
- OSM podlaskie-261108. Odcinki [m] — DW651=1637.5. Przykładowe ref/way — DW651/254167413. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 5.3326 km. Liczba budynków wg planu — 123 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-102-152 (Data/Regions). Szwy — W podlaskie-101-153 · E podlaskie-103-153 · S podlaskie-102-152 · N podlaskie-102-154.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-71-D-a-1-4, N-34-71-D-a-2-3, N-34-71-D-a-3-2, N-34-71-D-a-4-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Gryszkańce (wieś) | 0768037 | 1564781 |
| Marcinkańce (część wsi) | 1011974 | 1333009 |
| Babańce (wieś) | 0767894 | 1265572 |
| Kolonia Sejny (wieś) | 0768126 | 651057 |
| Złota Wieś (część wsi) | 1012181 | 567981 |
| Łumbie (wieś) | 0768184 | 403088 |
| Klejwy (wieś) | 0768103 | 276071 |
| Klejwy (osada) | 0768110 | 275176 |
| Sejny (miasto) | 0977918 | 33735 |
| Zielonka (część wsi) | 1012175 | 302 |

Tabela typologii — [research/podlasie/miasteczka/README.md](../../../../research/podlasie/miasteczka/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-102-153-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-102-153/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-102-153*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-102-153-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
