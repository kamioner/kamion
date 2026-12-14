# tile-podlaskie-095-099-s25 — Podlaskie, pole 36/80

Etap 1, priorytet 36 w kolejce kart (plan.csv nr 23). Przedłuż S19 od dk8-s8-jeroniki. Sprawdź łącznice i drogi serwisowe. ADR dla zadania — do przydziału przez lidera.

- Ustaw `$rid = 'podlaskie-095-099'`. Siatka ADR 0203 (-5, -1), EPSG:2180 bbox [766731 593151 768779 595199], kotwica 767755 594175, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów 2002, gmin 2002013.
- OSM podlaskie-261108, przecięcia S19 na szwie wejściowym E N [m] 768779.0 593840.6 / 768779.0 594465.0. Odcinki [m] S19=169.6. Przykładowe ref/way S19/1151531638. Sprawdź w grafie oba kierunki, dostępność dla ciężarówek i stan budowy.
- Drogi 18.4305 km. Liczba budynków wg planu — 590 (BDOT10k). Pomiar BDOT10k w granicach województwa daje 590 (WORKING_VALUE).
- Zależności do odbioru — dk8-s8-jeroniki, s8-01. Szwy — W podlaskie-094-099 · E dk8-s8-jeroniki (istnieje) · S podlaskie-095-098 · N s8-01 (istnieje).
- GUGiK, NMT i orto 1:5000 (godła do sprawdzenia w WFS przed pobraniem) — N-34-106-D-b-2-2, N-34-106-D-b-2-4, N-34-107-C-a-1-1, N-34-107-C-a-1-3. BDOT10k GPKG wg powiatów powyżej.

## Miejscowości i zabudowa

| Miejscowość | TERYT SIMC | S19 w polu | Budynki WORKING_VALUE |
|---|---|---:|---:|
| Choroszcz (miasto) | 0922811 | 321.7 m | 577 |
| Jeroniki (wieś) | 0025129 | 204.8 m | 4 |
| Sienkiewicze (wieś) | 0025307 | 98.5 m | 9 |
| Szumowo (część miasta) | 0922834 | 321.7 m | 83 |
| Zastawie Pierwsze (część miasta) | 0922863 | poza osią | 1 |

Sprawdź układ zabudowy, skrzyżowania, przystanki, kościoły i cerkwie na ortofoto i w BDOT10k. Punkty kontroli OSM (E N, m) — przystanek Choroszcz/Baczyńskiego (767092 594294), przystanek Choroszcz/Cmentarz Żydowski (767742 594448), przystanek Choroszcz/Kościuszki (767233 594136), przystanek Choroszcz/Kościuszki (B) (767339 594196), przystanek Choroszcz/Kościuszki 3 (766977 593949), przystanek Choroszcz/Kościuszki 6 (767000 593957), przystanek Choroszcz/Mickiewicza (767032 594260), przystanek Choroszcz/Mickiewicza Nexmar (767624 594935), przystanek Choroszcz/Mickiewicza Nexmar (B) (767635 594936), przystanek Choroszcz/Szkoła (766815 594117), przystanek Choroszcz/Witosa (767641 594412). Nie sumuj części miejscowości z obszarami nadrzędnymi.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-podlaskie-095-099-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/podlaskie-095-099/, prywatne produkty tego ID, Data/SourceManifests/*podlaskie-095-099*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-podlaskie-095-099-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
