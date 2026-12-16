# tile-podlaskie-085-142-s25 — Podlaskie, pole 487/573

Etap 1, priorytet 487 w kolejce kart (plan.csv nr 388). Ośrodek odniesienia wg planu — brak w planie. ADR dla zadania — do przydziału przez lidera.

Sprawdź włączenia do osi S/DK i ciągłość dojazdów lokalnych.

- Ustaw `$rid = 'podlaskie-085-142'`. Siatka ADR 0203 (-15, 42), EPSG:2180 bbox [746251 681215 748299 683263], kotwica 747275 682239, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2012, gmin 2012052.
- OSM podlaskie-261108. Odcinki [m] — S61=4174.9. Przykładowe ref/way — S61/265528767 S61/224282803. Wyznacz przecięcia na szwach, sprawdź oba kierunki, zakazy dla ciężarówek i stan budowy.
- Drogi 17.6654 km. Liczba budynków wg planu — 122 (OSM, WORKING_VALUE dla całego pola).
- Zależności do odbioru — podlaskie-086-142 (karta 344). Szwy — W podlaskie-084-142 · E podlaskie-086-142 · S podlaskie-085-141 · N podlaskie-085-143.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-82-B-a-3-1, N-34-82-B-a-3-2, N-34-82-B-a-3-3, N-34-82-B-a-3-4. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość z dostępnych ADMS_A | TERYT SIMC | Powierzchnia w polu [m²] |
|---|---|---:|
| Jankielówka (wieś) | 0766481 | 1633743 |
| Ziółkowo (wieś) | 0766788 | 1463026 |
| Korytki (wieś) | 0766529 | 541201 |
| Planta (wieś) | 0766593 | 322112 |
| Podwronowo (część wsi) | 1013690 | 265296 |
| Pierwsza Linia (część wsi) | 1013594 | 220166 |
| Wysokie (wieś) | 0766771 | 135892 |
| Druga Linia (część wsi) | 1013341 | 111644 |
| Wronowo (wieś) | 0766765 | 16919 |
| Witówka (wieś) | 0766759 | 7620 |
| Dwór (część wsi) | 1013358 | 3870 |

Tabela typologii — [research/podlasie/wies/README.md](../../../../research/podlasie/wies/README.md). Sprawdź dojazdy do zabudowy i szerokości bram.

Dobierz wzorzec tylko po potwierdzeniu obrysu i funkcji na ortofoto i w BDOT10k. Wymiary z typologii traktuj jako WORKING_VALUE. Dla zagród sprawdź `research/podlasie/wies/README.md` (Parametry startowe). Porównaj wjazdy, przystanki, skrzyżowania i dominanty z widoku kierowcy. Przecięcie granicy miejscowości z polem nie potwierdza przebiegu drogi przez zabudowę.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-085-142-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-085-142/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-085-142*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-085-142-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
