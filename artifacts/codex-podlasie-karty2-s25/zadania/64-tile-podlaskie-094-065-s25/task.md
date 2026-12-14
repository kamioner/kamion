# tile-podlaskie-094-065-s25 — Podlaskie, pole 64/80

Etap 1, priorytet 64 w kolejce kart (plan.csv nr 251). Przedłuż DK19 od podlaskie-094-066. Zweryfikuj przejścia przez miejscowości i wloty dróg lokalnych. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-094-065'`. Siatka ADR 0203 (-6, -35), EPSG:2180 bbox [764683 523519 766731 525567], kotwica 765707 524543, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2010, gmin 2010032.
- OSM podlaskie-261108, przecięcia DK19 na szwie wejściowym E N [m] 765331.9 525567.0. Odcinki [m] DK19=1899.9. Przykładowe ref/way DK19/311317147. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 6.8314 km. Liczba budynków wg planu — 214 (OSM). Pomiar BDOT10k w granicach województwa daje 187 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-094-066. Szwy — W podlaskie-093-065 · E podlaskie-095-065 · S podlaskie-094-064 · N podlaskie-094-066.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-130-B-d-3-1, N-34-130-B-d-3-2, N-34-130-B-d-3-3, N-34-130-B-d-3-4. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | DK19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Żurobice (wieś) | 0028406 | 1899.9 m | 187 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — kult Chapel of St. John Paul II (766223 524843), kult Kaplica (766152 524868), przystanek  (765325 525408), przystanek  (766361 524869). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-094-065-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-094-065/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-094-065*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-094-065-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
