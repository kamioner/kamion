# tile-podlaskie-093-064-s25 — Podlaskie, pole 66/80

Etap 1, priorytet 66 w kolejce kart (plan.csv nr 279). Przedłuż DK19 od podlaskie-093-065. Zweryfikuj przejścia przez miejscowości i wloty dróg lokalnych. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-093-064'`. Siatka ADR 0203 (-7, -36), EPSG:2180 bbox [762635 521471 764683 523519], kotwica 763659 522495, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2010, gmin 2010032 2010092.
- OSM podlaskie-261108, przecięcia DK19 na szwie wejściowym E N [m] 764573.4 523519.0. Odcinki [m] DK19=2493.5. Przykładowe ref/way DK19/311317147. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 6.7927 km. Liczba budynków wg planu — 168 (OSM). Pomiar BDOT10k w granicach województwa daje 146 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-093-065. Szwy — W podlaskie-092-064 · E podlaskie-094-064 · S podlaskie-093-063 · N podlaskie-093-065.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-130-B-c-4-4, N-34-130-B-d-3-3, N-34-130-D-a-2-2, N-34-130-D-b-1-1. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | DK19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Romanówka (wieś) | 0039746 | poza osią | 5 |
| Wiercień Duży (wieś) | 0039893 | 2150.9 m | 123 |
| Wiercień Mały (wieś) | 0039901 | poza osią | 18 |
| Żurobice (wieś) | 0028406 | 342.5 m | 0 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — brak trafień, zweryfikuj w danych źródłowych. Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-093-064-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-093-064/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-093-064*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-093-064-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
