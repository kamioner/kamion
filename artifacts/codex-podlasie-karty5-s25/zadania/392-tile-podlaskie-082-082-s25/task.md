# tile-podlaskie-082-082-s25 — Podlaskie, pole 392/573

Etap 1, priorytet 392 w kolejce kart (plan.csv nr 130). Ośrodek odniesienia wg planu — brak w planie. ADR dla zadania — do przydziału przez lidera.

Sprawdź włączenia do osi S/DK i ciągłość dojazdów lokalnych.

- Ustaw `$rid = 'podlaskie-082-082'`. Siatka ADR 0203 (-18, -18), EPSG:2180 bbox [740107 558335 742155 560383], kotwica 741131 559359, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2013, gmin 2013093.
- OSM podlaskie-261108. Odcinki [m] — DK66=2576.9 DW659=2106.9. Przykładowe ref/way — DK66/1451583682 DW659/277239845 DW659/611885198. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 8.9647 km. Liczba budynków wg planu — 254 (BDOT10k, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-082-081 (karta 391). Szwy — W podlaskie-081-082 · E podlaskie-083-082 · S podlaskie-082-081 · N podlaskie-082-083.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-118-A-c-4-1, N-34-118-A-c-4-2, N-34-118-A-c-4-3, N-34-118-A-c-4-4. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Dąbrówka Kościelna (wieś) | 0407227 | 2861643 |
| Wojny-Piecki (wieś) | 0407530 | 772878 |
| Wojny-Pogorzel (wieś) | 0407552 | 380408 |
| Nowe Gierałty (wieś) | 0407285 | 173842 |
| Pułazie-Świerże (wieś) | 0407339 | 5533 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-082-082-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-082-082/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-082-082*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-082-082-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
