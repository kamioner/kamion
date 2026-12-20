# ADR 1009 — region `dk8-korycin-08` (DK8 Katrynka → Korycin, odcinek 7, plan d67-etap5)
Status: przyjęty do odbioru GIS (zadanie `tile-dk8-korycin-08-s25`, gałąź `tile-dk8-korycin-08-s25`, 2026-12-20); odbiór playera (import Win64 + visual-qa High clear/overcast) **oczekuje na uzgodnienie z liderem**. Bez zmian w `ProjectSettings/`, `Packages/`, asmdef, bez kasowania `.meta`.
Powiązane: ADR 0203 (siatka), 0166 (potok regionu ≠ C), 0209 (pin NMT / szew), 0960 (luki NMT/PRG), plan `Data/Plans/d67-etap5/PLAN.md`, kolejka `queue.csv` (zależność: dk8-korycin-07).

## Decyzja
1. **Region** `dk8-korycin-08`: EPSG:2180 bbox [772875, 613631, 774923, 615679] (2048 × 2048 m, komórka (-2,9) siatki ADR 0203), origin (773899, 614655, **147,93 m** PL-EVRF2007-NH z NMT), powiat 2008 + `teryt_powiat_extra` 2002 (i 2011 dokładane przez `--offline-index` z `powiaty_for_bbox`), rejestr bez flag rail/water; status regionu `definition_only` do odbioru. `sources.authored.json` z pinem **`nmt_year: "2025"`** (mechanizm ADR 0209, jak dk8-korycin-01 na początku łańcucha DK8) — wszystkie godła kafla i sąsiednich 06/07/09 to akt_rok 2025 (`Data/Plans/d67-etap5/arkusze.csv`), więc brak szwu roczników NMT: N-34-107-A-a-2-2, N-34-107-A-b-1-1, N-34-95-C-c-4-4, N-34-95-C-d-3-3 (2025); orto 2024: te same 4 godła. Indeks offline `wave-offline-nmt/orto-dk8-korycin-08`.
2. **Staging prywatny** (cache F: tylko do odczytu): własny skrypt `artifacts/tile-dk8-korycin-08-s25/stage.ps1` (`stage-podlasie.ps1` zna tylko `podlaskie-NNN-NNN`). Odpięte junctiony `Data/raw/{gugik,osm,derived}` (usunięcie tylko reparse point, bez wchodzenia do main), skopiowane **18 plików** z `F:\kamion-archiwum\cache-prep\dk8-korycin-08` (4 NMT asc, 4 orto tif, 9 paczek powiatowych bdot10k/lod1-2024/lod2-2017 dla 2002/2008/2011, `podlaskie-261108.osm.pbf`), każdy zweryfikowany SHA256+size względem `Data/SourceManifests` przed i po kopii (CheckOnly 18/18 + pełny przebieg, 745 MB). Kesz OSM (`bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl`, 101 898 964 B, SHA `edaf7652…`) skopiowany z main do prywatnego derived. Pozostałe junctiony `Data/raw/*` nietknięte; nic nie zapisano do wspólnych junctionów ani do `Data/raw/derived` main.
3. **Build** (wszystko przez `scripts/cli-jobs/wgpy.cmd`, cwd = worktree): `ingest.py --region dk8-korycin-08` → „accepted offline index”; `build_region.py --region dk8-korycin-08 --offline-index` exit 0; `build_world.py --region dk8-korycin-08 --check-route` exit 0 („trasa OK (12 węzłów)"); `build_world.py --region dk8-korycin-08 --context --refresh-restrictions` exit 0 w **439 s** pod slotem heavy (3/5, zwolniony po export-route); `export-route.py --region dk8-korycin-08` → 3129 pkt, 6257 m (S→N→S) → `route_start.json`.

## Wyniki (zmierzone, z generated/* i logów)
- Graf: **10 węzłów, 10 krawędzi**, 3,77 km (trunk 2653 m, unclassified 1018 m, service 99 m). DK8 = 7 krawędzi `trunk` `ref=8` na 3 way (**99899994, 337082087, 337082082**), łącznie **2653,1 m** w kaflu; wszystkie `lanes=2`, `oneway=no`, `maxspeed` 90 (4 krawędzie) / 60 (3). Pokrycie tagów na trasie: maxspeed 1.0, surface 1.0, lanes 0.132 (reszta z defaultu 2), turn:lanes 0.0.
- **Szwy planu** (oba kierunki, z `szwy.csv`): S 07→08 (774834.9, 613631.0) = koniec krawędzi `w99899994:1154985860-2377747641`, Δ **0,022 m** od punktu planu; N 08→09 (773361.3, 615679.0) = koniec `w337082082:1639233749-12098862745`, Δ **0,03 m**. `route_endpoints.json` wskazuje dokładnie te punkty (start/end = 0,0 m od planu); `--check-route` OK (12 węzłów trasy). Sąsiedzi 07/09 nie są jeszcze zbudowani (queue: czeka_na_dane) — porównanie geometrii szwu opiera się na wspólnym way OSM + węzłach brzegowych; pełny raport `qa/seams.py` po buildzie sąsiadów.
- **HGV / mosty / budowa** (sonda `qa_probe.py` z PBF, pas 300 m od osi DK8): tylko `maxaxleload=11.5` na wszystkich 3 way DK8; **brak** `hgv=no`, `maxweight`, `maxheight`, `hazmat` w paśmie (ograniczenia `maxweight=10/8` z planu leżą na drogach bocznych innych kafli). Mosty na DK8 w kaflu: **0** (żadna krawędź bez `bridge=*`). `highway=construction`/`proposed` w kaflu i paśmie 300 m: **0**. Relacje zakazu skrętu: **0** (`turn_restrictions.json` puste po `--refresh-restrictions`) — brak w OSM nie oznacza legalności (UNVERIFIED). Przejezdność zestawu: skrajnia UNVERIFIED.
- Teren: 2049 × 2049 próbek, `missing_samples = 0`, NMT 2025, **137,78–168,35 m** EVRF2007-NH (śr. 147,10; kotwica 147,93; nachylenie p50 2,72°, p99 14,59°; rzędna trasy 141,91–154,11). Orto: 8192 × 8192 px 0,25 m, `missing_pixels = 0`. Margines 32 m sprawdzony przez `--offline-index` (exit 0); pokrycie rdzenia 100 % wg `pokrycie.csv`.
- Budynki: **54** (40 `gugik_lod1_2024`, 10 `bdot10k_storeys`, 4 default; obrysy BDOT10k 50, OSM 4; wysokość p50 4,91 m, max 9,45 m).
- Świat: **64 chunki GLB, 369 MiB High / 115 MiB Low**; road consistency **0 na trasie i 0 poza**; ściany terenu > 0,15 m: **0**; far_field High 88 924 / Low 10 506 tris; KRTG v2 przebudowany (10 węzłów / 10 krawędzi, Nav bytes wygenerowane, **nie commitowane** — ADR 0166).
- QA (`qa_report.py`, PNG `docs/reports/map/dk8-korycin-08_*`, obejrzane): trasa 2653,1 m / 7 krawędzi. Wyrównanie OSM–orto (3 przekroje trunk): przesunięcie osi +1,12 / +1,12 / +1,44 m (IQR 3,75–5,56), szerokość asfaltu na orto ~8–12 m vs wygenerowane 8,0–8,5 m (BDOT10k, ADR 0301) — ta sama klasa odchyłki jak w innych kaflach wiejskich (WORKING_VALUE, pomiar w playerze przy odbiorze).
- Testy budżetowe: `test_budget_0221.py test_typology_0238.py test_world_v31.py test_hero_bridge.py` → **75 passed, 2 skipped w 104,89 s** (exit 0).

## QA wizualne (bez Unity — import Win64 czeka na lidera)
`junction_topview.py` z chunków GLB (6 widoków: 4 skrzyżowania + oba szwy, `junction_checks.authored.json` wygenerowany skryptem `gen_junction_checks.py`) — obejrzane: DK8 dochodzi ciągłą jezdnią 2-pasową do obu szwów (S way 99899994 przez las, N way 337082082 przez pola), oś zgodna z ortofoto; skrzyżowania zgodne z orto (T z drogą lokalną na n1639233749, wjazd polny na n2104266232, dwa zjazdy do zatoki parkingowej na n2377747641 / n2377747810). **Odbiór playera (High clear + overcast, przejazd obu szwów 07↔08↔09 w obie strony) oznaczony jako oczekujący.**

## Pliki oddane
`Data/Regions/dk8-korycin-08/` (region.yaml, overrides.yaml, route_endpoints.json, turn_restrictions.json, sources.authored.json, junction_checks.authored.json, build_manifest.json, roads.graph.json, terrain.json, ortho.json, buildings.geojson, route_start.json, generated/*.json), `Data/SourceManifests/dk8-korycin-08-far-field.manifest.json` (+ istniejące wcześniej `*dk8-korycin-08*.json`), `docs/reports/map/dk8-korycin-08_*` (qa.json + 4 PNG), ten ADR, STATUS.md. Dowody: `artifacts/tile-dk8-korycin-08-s25/` (worktree + kopia w main): stage.ps1, stage.log, ingest.log, build_region.log, check_route.log, qa_probe.py, qa_probe.json/.log, build_world.log, export_route.log, pytest_gis.log, qa_report.log, gen_junction_checks.py, topview.log, topview/*.jpg, qa/*.jpg (960 px), WYNIKI.md. Duże produkty (derived: heightmap/orto/GLB 593 MB) tylko w worktree — poza gitem, do odtworzenia komendami wyżej. Nav bytes `game/.../Nav/dk8-korycin-08_route.bytes` wygenerowane, nie commitowane (ADR 0166).

## Otwarte
1. Import Win64 + visual-qa High clear/overcast i przejazd obu szwów (07↔08↔09) w obie strony w playerze — po uzgodnieniu z liderem.
2. Pełny raport szwów `qa/seams.py` dla par 07/08 i 08/09 po zbudowaniu sąsiadów (oba w kolejce czeka_na_dane).
3. Szerokość DK8: orto ~8–12 m asfaltu vs 8,0–8,5 m wygenerowane (BDOT clamp, ADR 0301) — do odbioru wizualnego; ewentualny override szerokości jako authored_override.
4. `turn:lanes` = 0 na trasie — strzałki kierunkowe na wlotach nieodtworzone (jak w innych kaflach korytarza).

## Odtworzenie
```
pwsh artifacts/tile-dk8-korycin-08-s25/stage.ps1            # staging prywatny z cache F: (po odpięciu junctionów)
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ingest.py --region dk8-korycin-08
cmd /c ...\wgpy.cmd tools/worldgen/build_region.py --region dk8-korycin-08 --offline-index
cmd /c ...\wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-08 --check-route
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-dk8-korycin-08-s25
cmd /c ...\wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-08 --context --refresh-restrictions
cmd /c ...\wgpy.cmd scripts/export-route.py --region dk8-korycin-08
cmd /c ...\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
pwsh scripts/unity-slot.ps1 -Release -Owner tile-dk8-korycin-08-s25
cmd /c ...\wgpy.cmd tools/worldgen/qa_report.py --region dk8-korycin-08
cmd /c ...\wgpy.cmd tools/worldgen/qa/junction_topview.py --region dk8-korycin-08 --out artifacts/tile-dk8-korycin-08-s25/topview
```
