# tile-podlaskie-093-060-s25 — Podlaskie, pole 72/80

Etap 1, priorytet 72 w kolejce kart (plan.csv nr 350). Przedłuż DK19 od podlaskie-092-060. Zweryfikuj przejścia przez miejscowości i wloty dróg lokalnych. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-093-060'`. Siatka ADR 0203 (-7, -40), EPSG:2180 bbox [762635 513279 764683 515327], kotwica 763659 514303, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2010, gmin 2010011.
- OSM podlaskie-261108, przecięcia DK19 na szwie wejściowym E N [m] 762635.0 513687.1. Odcinki [m] DK19=455.6 DW693=2457.7. Przykładowe ref/way DW693/31581383 DK19/1305737261 DW693/31582167. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 37.5301 km. Liczba budynków wg planu — 1952 (OSM). Pomiar BDOT10k w granicach województwa daje 1998 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-092-060. Szwy — W podlaskie-092-060 · E podlaskie-094-060 · S podlaskie-093-059 · N podlaskie-093-061.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-130-D-a-4-2, N-34-130-D-a-4-4, N-34-130-D-b-3-1, N-34-130-D-b-3-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | DK19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Siemiatycze (miasto) | 0923360 | 455.6 m | 1998 |
| Słowiczyn (część miasta) | 0923414 | poza osią | 11 |
| Zamoście (część miasta) | 0923437 | poza osią | 119 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — kult Cerkiew pw. Zmartwychwstania Pańskiego (763553 514059), kult Kaplica pw. Świętej Teresy od Jezusa (762690 514201), kult Kościół pw. Wniebowzięcia Najświętszej Maryi Panny (762654 514062), kult Kościół pw. Świętego Andrzeja Boboli (763999 514309), kult Sala Królestwa Świadków Jehowy (763783 514468), przystanek  (763735 514371), przystanek  (763736 514338), przystanek Osiedle Wysokie (763960 513739), przystanek Siemiatycze D.A. (763076 513906), przystanek ul. 11 Listopada - 1 (762827 513282), przystanek ul. Gen. W. Andersa (763842 513955), przystanek ul. Gen. W. Andersa (763856 514000), przystanek ul. Grodzieńska (762992 513913), przystanek ul. Grodzieńska (762999 513898), przystanek ul. Górna, droga nr. 693 (763996 514386), przystanek ul. Górna, droga nr. 693 (764046 514431), przystanek ul. Kasztanowa - 1 (763482 514404), przystanek ul. Kasztanowa - 1 (763515 514405), przystanek ul. Kasztanowa - 2 (763754 514435), przystanek ul. Kasztanowa - 2 (763772 514448), przystanek ul. Kasztanowa - 3 (Obrońców Westerplatte) (763973 514519), przystanek ul. Kasztanowa - 3 (Obrońców Westerplatte) (764028 514538), przystanek ul. Obrońców Monte Cassino (764326 514658), przystanek ul. Obrońców Monte Cassino (764334 514644), przystanek ul. Słowiczyńska - 1 (763299 514554), przystanek ul. Słowiczyńska - 1 (763332 514675), przystanek ul. Słowiczyńska - 2 (763441 514839), przystanek ul. Słowiczyńska - 2 (763494 514887), przystanek ul. Wysoka (763503 513925), przystanek ul. Wysoka (763540 513911). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-093-060-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-093-060/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-093-060*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-093-060-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
