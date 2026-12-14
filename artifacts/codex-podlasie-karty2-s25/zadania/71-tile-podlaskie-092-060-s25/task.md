# tile-podlaskie-092-060-s25 — Podlaskie, pole 71/80

Etap 1, priorytet 71 w kolejce kart (plan.csv nr 349). Przedłuż DK19 od podlaskie-092-061. Zweryfikuj przejścia przez miejscowości i wloty dróg lokalnych. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-092-060'`. Siatka ADR 0203 (-8, -40), EPSG:2180 bbox [760587 513279 762635 515327], kotwica 761611 514303, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2010, gmin 2010011.
- OSM podlaskie-261108, przecięcia DK19 na szwie wejściowym E N [m] 761583.1 515327.0 / 761592.0 515327.0 / 761607.5 515327.0. Odcinki [m] DK19=2365.1 DW690=56.3 DW693=89.3. Przykładowe ref/way DK19/1445093118 DK19/289231128 DK19/672966775. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 27.9623 km. Liczba budynków wg planu — 1343 (OSM). Pomiar BDOT10k w granicach województwa daje 1377 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-092-061. Szwy — W podlaskie-091-060 · E podlaskie-093-060 · S podlaskie-092-059 · N podlaskie-092-061.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-130-D-a-4-1, N-34-130-D-a-4-2, N-34-130-D-a-4-3, N-34-130-D-a-4-4. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | DK19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Siemiatycze (miasto) | 0923360 | 2365.1 m | 1377 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — kult Cerkiew pw. Świętych Apostołów Piotra i Pawła (762593 514262), kult Kaplica pw. Świętej Anny (762402 514332), kult Kościół Chrystusowy w Siemiatyczach (762045 513697), kult Muzeum Sztuki Sepulkralnej (762406 514377), przystanek Cmentarz Komunalny (762208 515182), przystanek Pl. Jana Pawła II - 1 (762573 513890), przystanek Pl. Jana Pawła II - 2 (762458 513930), przystanek ul. Bartosza Głowackiego - 2 (762331 515036), przystanek ul. Bartosza Głowackiego - 3 (762511 514761), przystanek ul. Bartosza Głowackiego - 4 (762594 514498), przystanek ul. Ciechanowiecka (762017 514817), przystanek ul. Ciechanowiecka/POM (762083 514721), przystanek ul. Legionów Piłsudskiego (762416 513347), przystanek ul. Legionów Piłsudskiego (762489 513345), przystanek ul. Ogrodowa (762265 513656), przystanek ul. Ogrodowa/Szkoła (762273 513659), przystanek ul. Ogrodowa/ZUS (762293 513525). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-092-060-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-092-060/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-092-060*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-092-060-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
