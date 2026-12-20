# tile-dk65-grajewo-12-s25 — WYNIKI (ADR 0991)

Gałąź `tile-dk65-grajewo-12-s25`, ostatni commit `9042a88dd0` (+ ADR/WYNIKI w kolejnym). Data: 2026-12-20. Region `dk65-grajewo-12`, EPSG:2180 [736011 632063 738059 634111], kotwica 737035 633087 **111.99 m** PL-EVRF2007-NH, powiat 2004 (far_field 2008). Status: **GIS green, odbiór playera oczekuje** (import Win64 nie uzgodniony z liderem — nie robiony).

## Wynik
- Staging prywatny: 13/13 plików z cache F: z SHA256+size zgodnymi z `Data/SourceManifests` (3 ASC NMT 2025, 3 TIF orto 2025 RGB 0,25 m, BDOT10k/LoD1 2024/LoD2 2017 powiatów 2004 i 2008, PBF podlaskie-261108). Junctiony `gugik/osm/derived` odpięte przed zapisem; main nietknięty. Kesz OSM z main użyty zamiast pełnego parse.
- `build_region --offline-index`: exit 0. Graf 5 węzłów / 3 krawędzie (DK65 primary 65 way 58807380 1245,5 m + way 23356619 1740,6 m; unclassified 767402761 20,5 m; 13 track odfiltrowane). NMT 2049² `missing_samples=0` (108,14–117,76 m); orto 8192² 0,25 m `missing_pixels=0`. Budynki 2 (BDOT10k, wysokości z kondygnacji). Brak `sources.authored.json` → bez pinu NMT. Styki roczników NMT z 11 i 13: wspólne godła wszystkie 2025 — brak szwu roczników.
- `build_world --context --refresh-restrictions` (slot heavy 10:07→zwolniony po testach): exit 0, **329,5 s**, 64 GLB **302 MiB High / 50 MiB Low**, 2 łańcuchy / 0 skrzyżowań, ściany terenu >0,15 m: **0**, road consistency na trasie: **0**, far_field High 62 796 / Low 7 731. KRTG przebudowany (Nav bytes nie commitowane).
- `export-route`: 1493 pkt, **2985 m** → `route_start.json`. `--check-route` OK (3 węzły).
- Szwy planu w obie strony: E→N i N→E po 3 węzły, 2986,1 m; węzły brzegowe dokładnie w przecięciach: 11→12 (738059.000, 632118.290) way 58807380 delta 0,000 m z=114,06; 12→13 (736020.354, 634111.000) way 23356619 delta 0,000 m z=115,89; DK65 primary 2 pasy na obu szwach; trzeci węzeł brzegowy unclassified (738059.0, 633195.601). `route_obstacles`: 0 kolizji, 0 wizualnych, **2 próbki no-surface** (pierwsza/ostatnia = krawędzie szwów).
- HGV/mosty/budowa na kaflu (z PBF): `maxaxleload=10`, maxspeed 90, brak `hgv`/`maxweight`/`maxheight`/`bridge`/`tunnel`/`construction`, 0 relacji zakazu. Kolej i woda w PBF+50 m: 0 — zgodne z rejestrem bez flag rail/water. PBF pokrywa bbox kafla.
- Testy: `test_budget_0221 test_typology_0238 test_world_v31 test_hero_bridge` → **75 passed, 2 skipped, 97,86 s**.
- QA wizualne bez Unity (obejrzane PNG/JPG): `docs/reports/map/dk65-grajewo-12_*.png` (oś OSM=BDOT10k na orto, 0,11 m; detektor orto +5,50 m to artefakt jasnego pobocza, szerokość 7,0 m = BDOT) + `topview/` 3 widoki z GLB (oba szwy DK65 ciągłe do krawędzi, zjazd unclassified zgodny z orto) + overlay OSM/BDOT.

## Liczby przed/po
- Przed: region `definition_only`, 4 pliki zlecone, brak derived/generated. Po: pełny build regionu; `region.yaml` nadpisany przez generator (źródła+SHA, kotwica z=111.99, `definition_only` zdjęte).
- Budżet kadru (mesh_budget, 12 kamer): **max High 1 885 328 tris** (`route_s0187`, hipoteza docs/06 §6 1,5–2 mln), **max Low 380 464** (≤ 600 tys.). Do pomiaru w playerze — WORKING_VALUE.

## Zmienione pliki (commitowane na gałęzi)
`Data/Regions/dk65-grajewo-12/` (region.yaml, overrides.yaml, route_endpoints.json, turn_restrictions.json, junction_checks.authored.json, build_manifest.json, roads.graph.json, terrain.json, ortho.json, buildings.geojson, route_start.json, generated/*.json), `Data/SourceManifests/dk65-grajewo-12-far-field.manifest.json`, `docs/reports/map/dk65-grajewo-12_{qa.json,hillshade_roads,ortho_alignment,roads_confidence,buildings_height_source}.png`, `docs/adr/0991-dk65-grajewo-12.md`, `STATUS.md`. Nie commitowane: `game/.../Nav/dk65-grajewo-12_route.bytes` (ADR 0166), `Data/raw/` (gitignored, prywatne). Brak zmian w ProjectSettings/Packages/asmdef/.meta.

## Dowody
`artifacts/tile-dk65-grajewo-12-s25/` (worktree) + kopia w `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-dk65-grajewo-12-s25\`: stage.ps1/stage.log, ingest.log, build_region.log, build_world.log, export-route.log, check-route.log, tests.log, qa_report.log, topview.log + topview/*.jpg (+960), route_obstacles.log, nosurface12.log, audit12.py/log, seam_check12.py/log, osm_coverage12.log, rail_probe12.log, water_probe12.log, align_debug12.log, overlay12.py/log, profile12.log, gen_junction_checks12.py/log, budget12.log, qa960/, WYNIKI.md. Duże produkty derived (457 MB) tylko w worktree.

## Czego nie zrobiłem / następny krok dla lidera
1. **Import Win64 + visual-qa High clear/overcast (przed/po) i przejazd szwów w obie strony w playerze** — nie uzgodnione; odbiór playera oczekujący. Komenda po uzgodnieniu (slot heavy, PHONE_RUN): `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-dk65-grajewo-12-s25` → `pwsh scripts/import-region.ps1 -Region dk65-grajewo-12` → `pwsh scripts/visual-qa.ps1 -Scene World_dk65-grajewo-12 -Tier High -Lighting clear|overcast -OutputDir artifacts/tile-dk65-grajewo-12-s25/vqa` → `-Release`.
2. Pełny raport szwów `tools/worldgen/qa/seams.py --tiles dk65-grajewo-11,dk65-grajewo-12` i `dk65-grajewo-12,dk65-grajewo-13` — po zbudowaniu sąsiadów.
3. 2 próbki no-surface na końcach trasy — sprawdzić po złożeniu 11 i 13.
4. Rów melioracyjny przy zjeździe 767402761 (orto, poza OSM waterway) — decyzja przy odbiorze korytarza.
5. 91 latarni z reguły + 62 słupy U-1a — weryfikacja na orto/playerze; 4 linie energetyczne w far_field.
