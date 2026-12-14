# tile-podlaskie-104-089-s25 — Podlaskie, pole 12/20

Przedłuż korytarz Białystok – Zabłudów – Bielsk Podlaski od szwu z podlaskie-105-089. Sprawdź każdy kierunek ruchu, ograniczenia ciężarowe i włączenia. Zachowaj ciągłość DK19 i dojazdy lokalne.

- Ustaw `$rid = 'podlaskie-104-089'`. Siatka ADR 0203 (4, -11), EPSG:2180 bbox [785163 572671 787211 574719], kotwica 786187 573695, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2002, gmin 2002143.
- OSM podlaskie-261108, przecięcia osi na szwie wejściowym E N [m] 787211.0 574621.5. To miejsca kontroli, kierunek oraz legalność trasy sprawdź w grafie. Odcinki [m] DK19=2102.4. Przykładowe ref/way DK19/568343155 DK19/568343156.
- Drogi 4.0214 km, budynki około 10 (BDOT10k, WORKING_VALUE). Wcześniejsze pola podlaskie-105-089. Wszystkie szwy do odbioru podlaskie-103-089 podlaskie-105-089 podlaskie-104-088 podlaskie-104-090.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-104-089-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-104-089/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-104-089*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-104-089-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
