# tile-podlaskie-097-120-s25 — Podlaskie, pole 80/80

Etap 1, priorytet 80 w kolejce kart (plan.csv nr 66). Przedłuż DK8 od podlaskie-097-119. Zweryfikuj przejścia przez miejscowości i wloty dróg lokalnych. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-097-120'`. Siatka ADR 0203 (-3, 20), EPSG:2180 bbox [770827 636159 772875 638207], kotwica 771851 637183, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2011, gmin 2011093.
- OSM podlaskie-261108, przecięcia DK8 na szwie wejściowym E N [m] 772372.3 636159.0. Odcinki [m] DK8=2067.5. Przykładowe ref/way DK8/1442015619 DK8/1384179546 DK8/1384179544. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 8.1286 km. Liczba budynków wg planu — 156 (BDOT10k). Pomiar BDOT10k w granicach województwa daje 156 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-097-119. Szwy — W podlaskie-096-120 · E podlaskie-098-120 · S podlaskie-097-119 · N podlaskie-097-121.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-095-A-c-4-1, N-34-095-A-c-4-2, N-34-095-A-c-4-3, N-34-095-A-c-4-4. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | DK8 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Chodorówka Nowa (wieś) | 0041140 | 1523.7 m | 105 |
| Dryga (wieś) | 0040940 | 543.8 m | 0 |
| Trzyrzecze (wieś) | 0041335 | poza osią | 51 |
| Żuchowo (część wsi) | 1012821 | poza osią | 7 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — kult Kościół pw. Matki Bożej Pocieszenia (771891 637710), przystanek  (771933 637877), przystanek  (771976 637608). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-097-120-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-097-120/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-097-120*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-097-120-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
