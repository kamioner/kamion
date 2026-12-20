# ADR 0990 — kafel `dk65-grajewo-11` (DK65 Mońki – Grajewo, odcinek 11, plan d67-etap3)
Status: przyjęty do odbioru GIS (ten agent, gałąź `tile-dk65-grajewo-11-s25`, 2026-12-20); odbiór playera (import Win64 + visual-qa High clear/overcast) **oczekuje na uzgodnienie z liderem**. Bez zmian w `ProjectSettings/`, `Packages/`, asmdef.
Powiązane: ADR 0203 (siatka), 0166 (potok regionu ≠ C), 0209 (pin NMT / szew), 0960 (luki NMT/PRG), plan `Data/Plans/d67-etap3/PLAN.md`, kolejka `queue.csv` (zależność: dk65-grajewo-10), ADR 0994 (kafel 15, wzorzec wykonania).

## Decyzja
1. **Region** `dk65-grajewo-11`: EPSG:2180 [738059, 632063, 740107, 634111], origin (739083, 633087, **110.11 m** PL-EVRF2007-NH z NMT), powiat 2004 (kafel 100 %; paczki 2008 tylko far_field wg `paczki-powiatowe.csv`), rejestr bez flag rail/water; `definition_only` zdjęte przez `build_region` po udanym buildzie. `sources.authored.json` **nie istnieje** → brak pinu NMT; użyty indeks offline `wave-offline-nmt/orto-dk65-grajewo-11` (NMT: A-c-4-3/A-c-4-4/C-a-2-1 **2025** + C-a-2-2 **2024**; orto 4 arkusze **2025**).
2. **Staging prywatny** (cache F: tylko do odczytu): własny skrypt `artifacts/tile-dk65-grajewo-11-s25/stage.ps1` (`stage-podlasie.ps1` zna tylko `podlaskie-NNN-NNN`). CheckOnly + staging: **15/15 plików** SHA256+size zgodne z `Data/SourceManifests` (4 NMT, 4 orto, BDOT10k/LoD1-2024/LoD2-2017 dla 2004 i 2008, OSM podlaskie-261108). Odpięte junctiony `Data/raw/{gugik,osm,derived}` (`[IO.Directory]::Delete`, bez wchodzenia do main; main `derived` bez grajewo-11; pozostałe junctiony nietknięte), pliki skopiowane do prywatnego `Data/raw`, kesz OSM `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` (101 898 964 B) z main. Kafel WGS84 22.59060–22.62299 E, 53.49954–53.51699 N leży wewnątrz `BBOX_WGS84` (22.19, 52.96, 23.65, 53.66).
3. **Build** (wszystko przez `wgpy.cmd`, cwd = worktree): `ingest.py --region dk65-grajewo-11` → rc 1 „accepted offline index"; `build_region.py --region dk65-grajewo-11 --offline-index` exit 0; `build_world.py --region dk65-grajewo-11 --context --refresh-restrictions` exit 0 w **424,0 s** pod slotem heavy (`tile-dk65-grajewo-11-s25`, 4/5, zwolniony po zakończeniu); `build_world --check-route` OK (2 węzły); `export-route.py` → 44 pkt, 86 m → `route_start.json`.

## Wyniki (zmierzone, z generated/* i logów)
- Graf: **37 węzłów, 37 krawędzi, 7226,1 m** (primary 1 — DK65 way 58807380, tertiary 8, unclassified 7, residential 13, service 8; 11 dróg `track` odfiltrowane). 7 węzłów brzegowych. Budynki: **152** (150 BDOT10k + 2 OSM; wysokości: 150 z storeys BDOT, 2 default; p50 4,5 m, max 7,5 m).
- Teren: NMT 2049², `missing_samples = 0`, 107.69–116.93 m EVRF2007; orto 8192² @ 0,25 m, `missing_pixels = 0/67 108 864`. **Styki roczników NMT wewnątrz kafla** (zmierzone, `nmt_seam11c.py`, margines 32 m): pokrycie 100 % (0 NaN / 4 464 769 komórek); arkusz 2024 C-a-2-2 dostarcza 265 305 komórek (pas południowy), 2025 resztę; na granicy roczników 2024|2025: 2068 par sąsiednich, mediana |dz| 0,210 m, p95 0,650 m, **max 1,970 m** (krawędź nodata arkusza 2024; w strefach nakładania arkuszy mozaika zgodna — brak ostrzeżeń `mosaic_nodes`).
- Świat: **64 chunki GLB, 350,8 MiB High / 97,1 MiB Low**, 68 332 instancje, `world/` 533 MB; far_field **63 551 High / 7 154 Low** tris; 8 kamer kontrolnych (3 × route driver-eye + `ortho_tile` + 4 krawędzie); KRTG v2 4,7 KB (37 węzłów/37 krawędzi, 1 krawędź z tagiem limit, `dk65-grajewo-11_route.bytes` wygenerowany, **nie commitowany** — jak ADR 0166); terrain walls > 0,15 m: **0**; road consistency: **1** `lane_blind_end` poza trasą (`c:w441651576:3009043971-3009043968`); `route_obstacles`: trasa 86,3 m, **kolizje 0 / wizualne 0 / no-surface 0**.
- **Szwy planu** (oba kierunki, `seam_check11.py`): węzły brzegowe dokładnie w przecięciach planu — S 10→11 (738125.155, 632063.000, **delta 0,0000 m**) i W 11→12 (738059.000, 632118.290, **delta 0,0000 m**), oba way 58807380; trasa S→W i W→S OK po 2 węzły / 86,233 m. DK65: primary ref=65, 2 pasy, szer. 7,0 m, asfalt, maxspeed 90, **maxaxleload=10**, oneway=no. Sąsiedzi 10 i 12 nie są zbudowani w tym worktree, więc pełny raport `qa/seams.py` dla par 10/11 i 11/12 — po buildzie sąsiadów; porównanie „po obu stronach” opiera się na wspólnym way OSM + węzłach brzegowych (jak ADR 0994).
- **HGV / mosty / budowa** (audyt PBF via kesz, `audit11.py`): na DK65 tylko `maxaxleload=10`; **brak** `hgv`, `maxweight`, `maxheight`, `bridge`, `tunnel`, `construction` na drogach kafla; 0 relacji zakazu skrętu (`turn_restrictions.json` puste po `--refresh-restrictions`). **Most**: way 186190438 (tertiary, bridge=yes, layer=1) — wiadukt nad ciekiem wodnym na południe od DK65 (przy 738504, 632280); 2 filary, guardraile bridge 68 m. Rejestr bez flagi water → cieki/woda **nie są generowane** (na orto widać koryto — odnotowane). Skrajnia konkretnego zestawu UNVERIFIED.
- Testy budżetowe: `test_budget_0221 test_typology_0238 test_world_v31 test_hero_bridge` → **75 passed, 2 skipped, 109,27 s** (exit 0).

## QA wizualne (bez Unity — import Win64 czeka na lidera)
`qa_report.py` → 3 PNG w `docs/reports/map/dk65-grajewo-11_*.png`. `junction_topview.py` (19 widoków: 12 skrzyżowań + wiadukt + oba szwy, `artifacts/tile-dk65-grajewo-11-s25/topview/*.jpg`, obejrzane w wersji ≤960 px): szwy S i W — DK65 dochodzi ciągłą 2-pasową jezdnią z linią przerywaną do krawędzi kafla dokładnie tam, gdzie na orto biegnie asfalt; wiadukt w186190438 — oś drogi zgodna z orto, koryto cieku bez wody (rejestr bez flagi water); skrzyżowania (np. j:n3009043983, j:n1743323040) — włączenia i zjazdy zgodne z orto, budynki na działkach jak na orto. **Odbiór playera (High clear + overcast, przejazd obu szwów w obie strony) oznaczony jako oczekujący.**

## Pliki oddane
`Data/Regions/dk65-grajewo-11/` (region.yaml, overrides.yaml, route_endpoints.json, turn_restrictions.json, junction_checks.authored.json, build_manifest.json, roads.graph.json, terrain.json, ortho.json, buildings.geojson, route_start.json, generated/*.json), `Data/SourceManifests/dk65-grajewo-11-far-field.manifest.json` (+ istniejące wcześniej `*dk65-grajewo-11*.json`), `docs/reports/map/dk65-grajewo-11_*`, ten ADR, STATUS.md. Dowody: `artifacts/tile-dk65-grajewo-11-s25/` (worktree + kopia w repo głównym). Duże produkty (derived: heightmap/orto/world GLB 533 MB) tylko w worktree — poza gitem, do odtworzenia komendami niżej.

## Otwarte
1. Import Win64 + visual-qa High clear/overcast (przed/po) i przejazd obu szwów w obie strony w playerze — po uzgodnieniu z liderem.
2. Pełny raport `qa/seams.py` dla par 10/11 i 11/12 po zbudowaniu sąsiadów (kolejka: 10 i 12 czekają na dane).
3. Styk roczników NMT 2024|2025 wewnątrz kafla: max |dz| 1,970 m na krawędzi nodata arkusza 2024 — do odbioru wizualnego (czy teren „uskokuje” przy przejeździe DK65 na południe od y=632230).
4. Ciek wodny pod wiaduktem w186190438 widoczny na orto, niegenerowany (rejestr bez flagi water) — decyzja lidera przy odbiorze korytarza.
5. 1 `lane_blind_end` poza trasą (`c:w441651576`) — bez wpływu na DK65.

## Odtworzenie
```
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ingest.py --region dk65-grajewo-11
cmd /c ...\wgpy.cmd tools/worldgen/build_region.py --region dk65-grajewo-11 --offline-index
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-dk65-grajewo-11-s25
cmd /c ...\wgpy.cmd -u tools/worldgen/roads/build_world.py --region dk65-grajewo-11 --context --refresh-restrictions
cmd /c ...\wgpy.cmd -u tools/worldgen/roads/build_world.py --region dk65-grajewo-11 --check-route
cmd /c ...\wgpy.cmd -u scripts/export-route.py --region dk65-grajewo-11
pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner tile-dk65-grajewo-11-s25
cmd /c ...\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
