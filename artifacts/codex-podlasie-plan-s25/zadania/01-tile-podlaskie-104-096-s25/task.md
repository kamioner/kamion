# tile-podlaskie-104-096-s25 — Podlaskie, pole 1/20

Przedłuż korytarz Białystok – Zabłudów – Bielsk Podlaski od szwu z bialystok-dojlidy-zabludowska. Sprawdź każdy kierunek ruchu, ograniczenia ciężarowe i włączenia. Zachowaj ciągłość DK19 i dojazdy lokalne.

- Ustaw `$rid = 'podlaskie-104-096'`. Siatka ADR 0203 (4, -4), EPSG:2180 bbox [785163 587007 787211 589055], kotwica 786187 588031, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2002, gmin 2002143.
- OSM podlaskie-261108, przecięcia osi na szwie wejściowym E N [m] 785163.0 587933.0. To miejsca kontroli, kierunek oraz legalność trasy sprawdź w grafie. Odcinki [m] DK19=1219.6. Przykładowe ref/way DK19/264842824 DK19/70546013 DK19/1279979874.
- Drogi 17.2996 km, budynki około 275 (BDOT10k, WORKING_VALUE). Wcześniejsze pola bialystok-dojlidy-zabludowska. Wszystkie szwy do odbioru bialystok-dojlidy-zabludowska podlaskie-105-096 podlaskie-104-095 podlaskie-104-097.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-104-096-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-104-096/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-104-096*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-104-096-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
