# tile-podlaskie-069-089-s25 — Podlaskie, pole 23/80

Etap 1, priorytet 23 w kolejce kart (plan.csv nr 201). Przedłuż S8 od podlaskie-070-089. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-069-089'`. Siatka ADR 0203 (-31, -11), EPSG:2180 bbox [713483 572671 715531 574719], kotwica 714507 573695, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2014, gmin 2014011 2014052.
- OSM podlaskie-261108, przecięcia S8 na szwie wejściowym E N [m] 715531.0 572865.3 / 715531.0 572901.4. Odcinki [m] DK66=2896.5 S8=445.2. Przykładowe ref/way DK66/192044278 DK66/367411632 DK66/189738833. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 8.6116 km. Liczba budynków wg planu — 52 (BDOT10k). Pomiar BDOT10k w granicach województwa daje 52 (WORKING_VALUE).
- Zależności do odbioru — podlaskie-070-089. Szwy — W podlaskie-068-089 · E podlaskie-070-089 · S podlaskie-069-088 · N podlaskie-069-090.
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-117-A-b-1-2, N-34-117-A-b-1-4, N-34-117-A-b-2-1, N-34-117-A-b-2-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S8 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Nagórki-Jabłoń (wieś) | 0411051 | poza osią | 3 |
| Nowe Zakrzewo (wieś) | 0411080 | poza osią | 7 |
| Stare Krajewo (wieś) | 0411223 | poza osią | 19 |
| Sędziwuje (wieś) | 0411217 | 440.2 m | 23 |
| Zambrów (miasto) | 0957637 | 5.0 m | 0 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — brak trafień, zweryfikuj w danych źródłowych. Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-069-089-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-069-089/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-069-089*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-069-089-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
