# ADR 1012 — region `dk8-korycin-11` (DK8 Katrynka → Korycin, odcinek 11, plan d67-etap5)

Status: Proposed (agent `tile-dk8-korycin-11-s25`, gałąź `tile-dk8-korycin-11-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera. Bez zmian w `ProjectSettings/`, `Packages/`, asmdef.
Powiązane: ADR 0203 (siatka), 0166 (potok regionu ≠ C), 0209 (pin NMT / szew), 0960 (luki NMT/PRG), 0319 (`steep_seam_shear`), plan `Data/Plans/d67-etap5/PLAN.md`, kolejka `queue.csv` (zależność: dk8-korycin-10), ADR 1011 (poprzedni odcinek).

## Decyzja
1. **Region** `dk8-korycin-11`: EPSG:2180 bbox [770827, 617727, 772875, 619775] (2048 × 2048 m, komórka (-3,11)), origin (771851, 618751, **137,14 m** PL-EVRF2007-NH z NMT), powiaty TERYT 2008 (kafel) + extra 2011; 2002 tylko far_field (paczki-powiatowe.csv). Region pozostaje `definition_only` do odbioru (plan: „Definicje nie aktywują regionów w playerze"). Rejestr bez flag rail/water (sprawdzone w region.yaml).
2. **Staging prywatny** (cache F: tylko do odczytu): własny skrypt `artifacts/tile-dk8-korycin-11-s25/stage.ps1` (`stage-podlasie.ps1` zna tylko `podlaskie-NNN-NNN`). CheckOnly: 18/18 plików SHA256+size zgodne z `Data/SourceManifests` (4 NMT 2025 `N-34-95-C-c-4-1/2/3/4`, 4 orto 2024, 9 paczek powiatowych 2002/2008/2011 BDOT10k/LoD1 2024/LoD2 2017, `podlaskie-261108.osm.pbf`) + kesz OSM `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` (SHA `edaf7652…`) z main. Pełny przebieg: odpięte junctiony `Data/raw/{gugik,osm,derived}` (usunięcie tylko reparse point, main nietknięty; pozostałe junctiony nietknięte), 18 plików skopiowanych do prywatnego `Data/raw` + kesz do prywatnego `derived`, SHA zgodne po kopii. Nic nie zapisano do wspólnych junctionów main.
3. **Pin NMT:** `Data/Regions/dk8-korycin-11/sources.authored.json` = `nmt_year: "2025"` (łańcuch DK8, ADR 0209). Wszystkie godła kafla 11 i sąsiednich 10/12 to akt_rok 2025 (arkusze.csv) → **brak szwu roczników NMT** na obu szwach. Użyty `--offline-index` (margines 32 m, ADR 0960).
4. **Build** (wszystko przez wgpy.cmd, cwd worktree, pierwszy plan): `ingest.py --region dk8-korycin-11` → „accepted offline index" (rc 1); `build_region.py --region dk8-korycin-11 --offline-index` exit 0; `build_world.py --region dk8-korycin-11 --check-route` → trasa OK (4 węzły); `build_world.py --region dk8-korycin-11 --context --refresh-restrictions` exit 0 w **~415 s** (log) pod slotem heavy (3/5, zwolniony po testach); `export-route.py --region dk8-korycin-11` → 525 pkt, 1048,9 m → `route_start.json`.

## Wyniki (zmierzone, z generated/* i logów)
- Graf: **8 węzłów, 5 krawędzie** (3,66 km: trunk 349 m + unclassified 3311 m), 6 węzłów brzegowych, 3 słabe składowe (największa 4 węzły; 2 małe = artefakty cięcia kafla na krawędziach — DK8 way 269734470 i w848651391), 0 ostrych załamań, 0 mostów. DK8 (trunk `ref=8`) = **1 way 269734470, 1 krawędź = 349,1 m** w kaflu, lanes 2, maxspeed 90, oneway=no (jedna jezdnia dwukierunkowa — zgodne z planem dla szwu 11→12), width z BDOT10k (5/5 spasowanych).
- **Szwy planu** (oba kierunki, EPSG:2180): S 10→11 plan (772785.1, 617727.0) = koniec krawędzi `w269734470:1639234097-292223291` (772785.134, 617727.0), **Δ 0,034 m**; E 11→12 plan (772875.0, 618064.3) = (772875.0, 618064.297), **Δ 0,003 m**. `route_endpoints.json` = dokładnie punkty planu (Δ 0,0); `--check-route` OK. Na szwie E override `steep_seam_shear` na way 269734470 (kąt 75,08° od normalnej, ADR 0319) — już w overrides.yaml. Sąsiedzi 10 zbudowany, 12 czeka_na_dane — pełny raport `qa/seams.py` po buildzie 12.
- **HGV / mosty / budowa** (PBF, pas 300 m od osi DK8): tylko `maxaxleload=11.5` i `maxspeed=90` na way 269734470; **brak** `hgv=no`, `maxweight`, `maxheight`, `hazmat` w pasie; 0 `construction`/`proposed`; 0 relacji `type=restriction` (`turn_restrictions.json` puste po `--refresh-restrictions`). Mostów na DK8 w kaflu: **0**. Dopuszczalność HGV/skrajnia zestawu UNVERIFIED.
- Teren: 2049 × 2049 próbek, `missing_samples = 0`, NMT 2025, **131,37–160,79 m** EVRF2007-NH (kotwica 137,14; trasa 147,05–147,63 m). Orto: 8192 × 8192 px 0,25 m, `missing_pixels = 0` (67 108 864 px).
- Budynki: **74** (LoD1 2024: 62, `bdot10k_storeys`: 10, default: 2; footprint BDOT10k 72 / OSM 2; p50 wysokości 4,96 m, max 7,32 m). W world: shed 52, house 20, office 2.
- Świat: **64 chunki GLB, 337 MiB High / 86 MiB Low**; road clearance 117 209 sprawdzone, `violations_after: 0`; road consistency **0 przypadków** (0 na trasie); terrain walls > 0,15 m: **0** (max 0,0); far_field High 67 002 / Low 6 627 tris; KRTG v2 8 węzłów / 5 krawędzi (Nav bytes wygenerowane, **nie commitowane** — ADR 0166); 8 kamer kontrolnych.
- QA (`qa_report.py`, PNG `docs/reports/map/dk8-korycin-11_*`, obejrzane): wyrównanie OSM–orto na DK8: przesunięcie osi mediana **−0,88 m** (IQR 6,0 m; 57 próbek), szerokość jezdni z orto mediana 11,0 m vs BDOT10k 8,0 m (odległość do osi BDOT 0,67 m) — WORKING_VALUE.
- Testy budżetowe: `test_budget_0221.py test_typology_0238.py test_world_v31.py test_hero_bridge.py` → **75 passed, 2 skipped w 70,51 s** (2 pominięcia z izolacji `Data/raw/derived`).

## QA wizualne (bez Unity — import Win64 czeka na lidera)
`junction_topview.py` z chunków GLB (3 widoki: 1 skrzyżowanie `junc_n1639234233` + oba szwy, `junction_checks.authored.json` wygenerowany skryptem) — obejrzane: DK8 dochodzi ciągłą jezdnią 2-pasową z oznakowaniem (P-1 + P-7b) do obu krawędzi szwów (S way 269734470 Δ0,034 m, E way 269734470 Δ0,003 m); skrzyżowanie z drogą polną zgodne z ortofoto. **Odbiór playera (High clear + overcast, przejazd obu szwów w obie strony, szew E 772875 618064,30 pod kątem — ADR 0319) oznaczony jako oczekujący.**

## Pliki oddane
`Data/Regions/dk8-korycin-11/` (region.yaml, overrides.yaml, sources.authored.json, route_endpoints.json, turn_restrictions.json, junction_checks.authored.json, build_manifest.json, roads.graph.json, terrain.json, ortho.json, buildings.geojson, route_start.json, generated/*.json), `Data/SourceManifests/dk8-korycin-11-far-field.manifest.json`, `docs/reports/map/dk8-korycin-11_*`, ten ADR, STATUS.md. Dowody: `artifacts/tile-dk8-korycin-11-s25/` (worktree + kopia w main): stage.ps1, stage.log, ingest.log, build_region.log, check_route.log, qa_probe.py/.json/.log, build_world.log, export_route.log, pytest_gis.log, qa_report.log, gen_junction_checks.py/.log, topview.log, topview/*.jpg (3), qa/*.jpg (7, 960 px), WYNIKI.md. Duże produkty (derived: heightmap/orto/GLB ~518 MB) tylko w worktree — poza gitem, do odtworzenia komendami wyżej. Nav bytes `game/.../Nav/dk8-korycin-11_route.bytes` wygenerowane, nie commitowane (ADR 0166).

## Otwarte
1. Import Win64 + visual-qa High clear/overcast i przejazd obu szwów (10↔11↔12) w obie strony w playerze — po uzgodnieniu z liderem.
2. Pełny raport szwów `qa/seams.py` dla pary 11/12 po zbudowaniu kafla 12 (10 już zbudowany — ADR 1011).
3. Szew E pod kątem 75,08° (`steep_seam_shear`, ADR 0319): pomiar przekroju 33,016 m wzdłuż szwu po obu stronach był w planie dla korygującego — do odbioru z kabiny i z góry nad E 772875 N 618064,30 w High clear i overcast (końce oznakowania, pobocza, wysokość na szwie).
4. Przesunięcie osi OSM względem orto (−0,88 m mediana) i szerokość jezdni z orto (~11 m vs BDOT 8,0 m) — WORKING_VALUE, pomiar w playerze przy odbiorze.
5. 2 słabe składowe grafu (artefakty brzegu kafla) — znikną po dołączeniu sąsiednich kafli.

## Odtworzenie
```
wgpy.cmd tools/worldgen/ingest.py --region dk8-korycin-11
wgpy.cmd tools/worldgen/build_region.py --region dk8-korycin-11 --offline-index
wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-11 --check-route
wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-11 --context --refresh-restrictions   # slot heavy
wgpy.cmd scripts/export-route.py --region dk8-korycin-11
wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
wgpy.cmd tools/worldgen/qa_report.py --region dk8-korycin-11
wgpy.cmd tools/worldgen/qa/junction_topview.py --region dk8-korycin-11 --out artifacts/tile-dk8-korycin-11-s25/topview
```
