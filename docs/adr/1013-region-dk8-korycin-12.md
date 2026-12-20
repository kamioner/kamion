# ADR 1013 — region `dk8-korycin-12` (DK8 Katrynka → Korycin, odcinek 12, plan d67-etap5)

Status: Proposed (agent `tile-dk8-korycin-12-s25`, gałąź `tile-dk8-korycin-12-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera. Bez zmian w `ProjectSettings/`, `Packages/`, asmdef.
Powiązane: ADR 0203 (siatka), 0166 (potok regionu ≠ C), 0209 (pin NMT / szew), 0960 (luki NMT/PRG), 0319 (`steep_seam_shear`), plan `Data/Plans/d67-etap5/PLAN.md`, kolejka `queue.csv` (zależność: dk8-korycin-11), ADR 1012 (poprzedni odcinek), ADR 1014 oczekiwany dla dk8-korycin-13.

## Decyzja
1. **Region** `dk8-korycin-12`: EPSG:2180 bbox [772875, 617727, 774923, 619775] (2048 × 2048 m, komórka (-2,11)), origin (773899, 618751, **147,15 m** PL-EVRF2007-NH z NMT), powiat TERYT 2011 (kafel); 2002/2008 tylko far_field (paczki-powiatowe.csv). Region pozostaje `definition_only` do odbioru (plan: „Definicje nie aktywują regionów w playerze"). Rejestr bez flag rail/water (sprawdzone w region.yaml i sondzie OSM).
2. **Staging prywatny** (cache F: tylko do odczytu): własny skrypt `artifacts/tile-dk8-korycin-12-s25/stage.ps1` (`stage-podlasie.ps1` zna tylko `podlaskie-NNN-NNN`). CheckOnly: 18/18 plików SHA256+size zgodne z `Data/SourceManifests` (4 NMT 2025 `N-34-95-C-c-4-2/c-4-4/d-3-1/d-3-3`, 4 orto 2024 te same godła, 9 paczek powiatowych 2002/2008/2011 BDOT10k/LoD1 2024/LoD2 2017, `podlaskie-261108.osm.pbf`) + kesz OSM `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` (SHA `edaf7652…`) z main. Pełny przebieg: odpięte junctiony `Data/raw/{gugik,osm,derived}` (usunięcie tylko reparse point; `fab` i pozostałe junctiony nietknięte; main zweryfikowany nietknięty), 18 plików skopiowanych do prywatnego `Data/raw` + kesz do prywatnego `derived`, SHA zgodne po kopii. Nic nie zapisano do wspólnych junctionów main.
3. **Zakres OSM:** kafel WGS84 23,1019–23,1344 E / 53,3530–53,3724 N leży wewnątrz BBOX wyciągu podlaskie-261108 (22,19 / 52,96 / 23,65 / 53,66) — pełne pokrycie.
4. **Pin NMT:** `Data/Regions/dk8-korycin-12/sources.authored.json` = `nmt_year: "2025"` (łańcuch DK8, ADR 0209). Wszystkie godła kafli 11/12/13 to akt_rok 2025, przy czym 12 współdzieli arkusze c-4-2 i c-4-4 z 11 oraz c-4-2 i d-3-1 z 13 → **brak szwu roczników NMT** na obu szwach planu. Użyty `--offline-index` (margines 32 m, ADR 0960); `missing_samples = 0` po kontroli.
5. **Build** (wszystko przez wgpy.cmd, cwd worktree, pierwszy plan): `ingest.py --region dk8-korycin-12` → „accepted offline index" (rc 1); `build_region.py --region dk8-korycin-12 --offline-index` exit 0; `build_world.py --region dk8-korycin-12 --check-route` → trasa OK (6 węzłów); `build_world.py --region dk8-korycin-12 --context --refresh-restrictions` exit 0 w **589,4 s** pod slotem heavy (1/5, zwolniony po testach); `export-route.py --region dk8-korycin-12` → 1454 pkt, 2907 m → `route_start.json`.

## Wyniki (zmierzone, z generated/* i logów)
- Graf: **19 węzłów, 15 krawędzi** (6,81 km: trunk 1751 m + unclassified 2106 m + tertiary 2002 m + service 948 m), 10 węzłów brzegowych, 4 słabe składowe (największa 11 węzłów; 3 małe = artefakty cięcia kafla na krawędziach), 0 ostrych załamań, 0 mostów. DK8 (trunk `ref=8`) = **1 way 269734470, 3 krawędzie = 1751,0 m** w kaflu, lanes 2, maxspeed 90, oneway=no (jedna jezdnia dwukierunkowa — zgodne z planem dla szwu 11→12), width z BDOT10k (15/15 spasowanych, 0 rozbieżności > 2 m).
- **Szwy planu** (oba kierunki, EPSG:2180): W 11→12 plan (772875.0, 618064.3) = koniec krawędzi `w269734470:9560826190-1639234208` (772875.0, 618064.297), **Δ 0,003 m**; N 12→13 plan (773225.1, 619775.0) = koniec krawędzi `w269734470:292223291-2377784852` (773225.062, 619775.0), **Δ 0,038 m**. `route_endpoints.json` = dokładnie punkty planu (Δ 0,0); `--check-route` OK (6 węzłów, start→via→end). Na szwie W override `steep_seam_shear` na way 269734470 (kąt 75,08° od normalnej, ADR 0319) — już w overrides.yaml. Sąsiedzi: 11 zbudowany (ADR 1012), 13 czeka_na_dane — pełny raport `qa/seams.py` po buildzie 13.
- **HGV / mosty / budowa** (PBF, pas 300 m od osi DK8): tylko `maxaxleload=11.5` i `maxspeed=90` na way 269734470; **brak** `hgv=no`, `maxweight`, `maxheight`, `hazmat` w pasie; 0 `construction`/`proposed`; 0 relacji `type=restriction` (`turn_restrictions.json` puste po `--refresh-restrictions`). Mostów na DK8 w kaflu: **0** (0 mostów w całym kaflu). Warstwy keszu OSM (roads/landuse/buildings/points) bez waterway/rail przecinających pas — zgodne z rejestrem bez flag rail/water. Dopuszczalność HGV/skrajnia zestawu UNVERIFIED.
- Teren: 2049 × 2049 próbek, `missing_samples = 0`, NMT 2025, **141,33–159,96 m** EVRF2007-NH (kotwica 147,15; trasa 147,65–156,91 m; nachylenie p50 1,83°, p99 13,0°). Orto: 8192 × 8192 px 0,25 m, `missing_pixels = 0` (67 108 864 px).
- Budynki: **79** (LoD1 2024: 66, `bdot10k_storeys`: 4, `osm_levels`: 1, default: 8; p50 wysokości 5,03 m, max 8,66 m). W world: house 18, shed 53, office 8.
- Świat: **64 chunki GLB, 348 MiB High / 88 MiB Low**; road clearance 100 371 sprawdzone, `violations_after: 0`; road consistency **0 przypadków** (0 na trasie); terrain walls > 0,15 m: **0** (max 0,0); far_field High 66 593 / Low 6 425; KRTG v2 19 węzłów / 15 krawędzi (Nav bytes wygenerowane, **nie commitowane** — ADR 0166); 13 kamer kontrolnych; znaki na trasie: B-33_90 co ~200–900 m + D-1 przy obu skrzyżowaniach DK8 (n1639234208, n292223291).
- QA (`qa_report.py`, PNG `docs/reports/map/dk8-korycin-12_*`, obejrzane): wyrównanie OSM–orto na DK8: przesunięcie osi mediana **+0,06 m** (IQR 3,47 m; 40 próbek; w lesie do −3,0 m — cień koron), szerokość jezdni z orto mediana 12,0 m vs BDOT10k 8,0 m (odległość do osi BDOT 0,52 m) — WORKING_VALUE.
- Testy budżetowe: `test_budget_0221.py test_typology_0238.py test_world_v31.py test_hero_bridge.py` → **75 passed, 2 skipped w 113,36 s** (2 pominięcia z izolacji `Data/raw/derived`).

## QA wizualne (bez Unity — import Win64 czeka na lidera)
`junction_topview.py` z chunków GLB (7 widoków: 5 skrzyżowań + oba szwy; `junction_checks.authored.json` wygenerowany skryptem) — obejrzane: DK8 dochodzi ciągłą jezdnią 2-pasową z oznakowaniem (linie krawędziowe + przerywana oś) do obu krawędzi szwów (W way 269734470 Δ0,003 m, N way 269734470 Δ0,038 m); skrzyżowania n1639234208 (zjazd tertiary) i n292223291 (4-way) zgodne z ortofoto 2024; pozostałe 3 skrzyżowania boczne zgodne. **Odbiór playera (High clear + overcast, przejazd obu szwów w obie strony, szew W 772875 618064,30 pod kątem — ADR 0319) oznaczony jako oczekujący.**

## Pliki oddane
`Data/Regions/dk8-korycin-12/` (region.yaml, overrides.yaml, sources.authored.json, route_endpoints.json, turn_restrictions.json, junction_checks.authored.json, build_manifest.json, roads.graph.json, terrain.json, ortho.json, buildings.geojson, route_start.json, generated/*.json), `Data/SourceManifests/dk8-korycin-12-far-field.manifest.json`, `docs/reports/map/dk8-korycin-12_*`, ten ADR, STATUS.md. Dowody: `artifacts/tile-dk8-korycin-12-s25/` (worktree + kopia w main): stage.ps1, stage.log, check_osm_bbox.py/.log, ingest.log, build_region.log, qa_probe.py/.json/.log, qa_probe2.py/.log, check_route.log, rs.py, rs_check.py, rs_check2.py + .log, build_world.log, export_route.log, pytest_gis.log, qa_report.log, gen_junction_checks.py/.log, topview.log, topview/*.jpg (7), qa/*.jpg (11, 960 px), stats.py, WYNIKI.md. Duże produkty (derived: heightmap/orto/GLB ~529 MB) tylko w worktree — poza gitem, do odtworzenia komendami wyżej. Nav bytes `game/.../Nav/dk8-korycin-12_route.bytes` wygenerowane, nie commitowane (ADR 0166).

## Otwarte
1. Import Win64 + visual-qa High clear/overcast i przejazd obu szwów (11↔12↔13) w obie strony w playerze — po uzgodnieniu z liderem.
2. Pełny raport szwów `qa/seams.py` dla par 11/12/13 po zbudowaniu kafla 13 (11 zbudowany — ADR 1012).
3. Szew W pod kątem 75,08° (`steep_seam_shear`, ADR 0319): do odbioru z kabiny i z góry nad W 772875 N 618064,30 w High clear i overcast (końce oznakowania, pobocza, wysokość na szwie; plan notuje pomiar przekroju 33,016 m wzdłuż szwu po obu stronach dla korygującego).
4. Przesunięcie osi OSM względem orto (+0,06 m mediana; −3 m w cieniu lasu) i szerokość jezdni z orto (~12 m vs BDOT 8,0 m) — WORKING_VALUE, pomiar w playerze przy odbiorze.
5. 3 słabe składowe grafu (artefakty brzegu kafla) — znikną po dołączeniu sąsiednich kafli.
6. Długość `route_start.json` (2907 m) vs suma krawędzi DK8 w kaflu (1751 m): polilinia trasy (1454 pkt, krok 2 m) biegnie w granicach 1,94 m od osi DK8 między punktami szwów, ale deklarowana długość przekracza długość osi — do wyjaśnienia przy odbiorze (ten sam wzorzec był w ADR 1012: 1048,9 m vs 349,1 m).

## Odtworzenie
```
wgpy.cmd tools/worldgen/ingest.py --region dk8-korycin-12
wgpy.cmd tools/worldgen/build_region.py --region dk8-korycin-12 --offline-index
wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-12 --check-route
wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-12 --context --refresh-restrictions   # slot heavy
wgpy.cmd scripts/export-route.py --region dk8-korycin-12
wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
wgpy.cmd tools/worldgen/qa_report.py --region dk8-korycin-12
wgpy.cmd tools/worldgen/qa/junction_topview.py --region dk8-korycin-12 --out artifacts/tile-dk8-korycin-12-s25/topview
```
