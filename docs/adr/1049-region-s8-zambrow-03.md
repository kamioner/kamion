# ADR 1049 — kafel `s8-zambrow-03`: S8 Jeżewo – Zambrów, odcinek 3

Status: Proposed (zadanie `tile-s8-zambrow-03-s25`, gałąź `tile-s8-zambrow-03-s25`), 2026-12-20. Do scalenia i odbioru Win64 przez lidera.
Powiązane: plan `Data/Plans/d67-etap8/PLAN.md`, ADR 0203 (siatka kafli), ADR 0166 (potok regionu ≠ C), ADR 0209 (wyjątki NMT), ADR 0210 (woda), ADR 0960 (luki NMT / PRG).

## Kontekst
Kafel `s8-zambrow-03` = komórka `(-16,-3)` siatki ADR 0203 w korytarzu etapu 8 (`S8 Jeżewo – Zambrów`).
- EPSG:2180 bbox: `[744203.0, 589055.0, 746251.0, 591103.0]` (2048×2048 m).
- Kotwica floating-origin: `(745227.0, 590079.0)`, `origin.z = 115.91 m` (NMT PL-EVRF2007-NH).
- TERYT powiatu: `2013` (rdzeń); `far_field` obejmuje powiaty `2013` i `2002`.
- Źródła offline z cache `F:\kamion-archiwum\cache-prep\s8-zambrow-03` (15 plików, 576,60 MiB, SHA-256 i rozmiary 15/15 zgodne z manifestami):
  - OSM: `podlaskie-261108.osm.pbf` (wewnątrz okna `BBOX_WGS84 = (22.19, 52.96, 23.65, 53.66)`).
  - NMT 1 m PL-EVRF2007-NH: `N-34-106-C-b-1-3`, `1-4`, `3-1`, `3-2` (wszystkie `2025-05-20`, brak `sources.authored.json` — jednolity rocznik).
  - Orto 0,25 m RGB: te same 4 godła (wszystkie `2024-05-27`, wyłącznie referencja i QA).
  - BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2013` i `2002`.

## Decyzja i realizacja
1. **Izolacja worktree**: odpięto junctiony `Data/raw/{derived,gugik,osm}` (`cmd /c rmdir`), dane skopiowano do prywatnego `Data/raw`. Potwierdzono brak zapisów do main (`Data/raw/derived/s8-zambrow-03` w main nie istnieje).
2. **`build_region.py --region s8-zambrow-03 --offline-index`** (1m54s):
   - Graf: `80` węzłów, `79` krawędzi (`tertiary` 20 / 4350,09 m, `service` 19 / 2336,18 m, `motorway` 18 / 4284,93 m, `unclassified` 14 / 3962,21 m, `motorway_link` 6 / 517,90 m, `residential` 2 / 875,87 m).
   - NMT: `missing_samples = 0`, `min = 111.15 m`, `mean = 116.903 m`, `max = 133.13 m`, `offset_m = 110.0`, `span_m = 25.0`.
   - Orto: `missing_pixels = 0` (`8192×8192`, `0.25 m`).
   - Budynki: `134` (`bdot10k_storeys = 128`, `default = 6`; funkcje: `budynek gospodarczy` 95, `budynek jednorodzinny` 33, `yes` 6).
   - Woda (ADR 0210): `water_sources.json` — BDOT `OT_PTWP_A = 7`, `OT_SWRS_L = 10`; OSM `areas = 6`, `lines = 1` (rz. Ślina, `way=179606279`).
3. **`build_world.py --region s8-zambrow-03 --context --refresh-restrictions`** (675,1 s; slot `heavy` 3/5 zajęty i zwolniony w `finally`) + `export-route.py`:
   - `64` chunki GLB, `388 MiB` High / `126 MiB` Low (`Data/raw/derived/s8-zambrow-03/world` = `546.2 MiB`).
   - `terrain walls > 0.15 m`: `0` (`max 0.0`).
   - Woda: `9` zbiorników (`22 213 + 16 m²` Ślina i stawy), `bed_nodes = 22 595`, `bed_lowered_m_max = 2.45 m`, `water_nodes_kept_by_road = 0`, arkusz `31 369 m² / 10 713 tris`.
   - `road clearance`: `51 611` sprawdzonych, `violations_after = 0`.
   - `forest hlod`: `271` komórek (`64 m`), `42 682` tris, `48 146` dalekich drzew zastąpionych.
   - `far_field`: High `41 021` tris (`2.98 MB`), Low `4 776` tris (`284 KB`); manifest `Data/SourceManifests/s8-zambrow-03-far-field.manifest.json`.
   - Trasa: `route_start.json` = `1072` pkt / `2143 m`; `--check-route` → `trasa OK (10 węzłów)`.

## Szwy, mosty, HGV i stan budowy
- **Szew E (`x = 746251`, od `s8-zambrow-02`)**:
  - `tam`: `w561329744` (`motorway`, S8, 2 pasy) → `y = 590784.706` (plan `590784.706036`, Δ = `0.036 mm`), kąt `12.35°`, NMT `121.600 m`.
  - `powrót`: `w561329749` (`motorway`, S8, 2 pasy) → `y = 590765.473` (plan `590765.472925`, Δ = `0.075 mm`), kąt `12.42°`, NMT `121.550 m`.
  - Rozstaw osi: `19.233 m`.
  - Dodatkowe przecięcia E (węzeł drogowy przecina krawędź kafla): 6 końców `motorway_link` (`362620647`, `362620648`×2, `362620651`×2, `362620654`), `362621783` (`tertiary`), `201278571` (`residential`), `957612906` (`service`, `access=no`).
- **Szew W (`x = 744203`, do `s8-zambrow-04`)**:
  - `tam`: `w519307022` (`motorway`, S8, 2 pasy) → `y = 590160.905` (plan `590160.905330`, Δ = `0.330 mm`), kąt `20.79°`, NMT `124.500 m`.
  - `powrót`: `w743442345` (`motorway`, S8, 2 pasy) → `y = 590140.548` (plan `590140.548220`, Δ = `0.220 mm`), kąt `20.79°`, NMT `124.570 m`.
  - Rozstaw osi: `20.357 m`.
  - Dodatkowe przecięcia W: `362620662` (`tertiary`), `176507017` (`unclassified`), `1195205560` (`service`).
- **Mosty/wiadukty (9 krawędzi)**:
  - S8: `543211010`/`543211013` (`32.81 / 32.53 m`), `519307027`/`519307024` nad rz. Ślina (`50.21 / 48.53 m`), wiadukty `519307021`/`519307019` (`20.19 / 18.10 m`).
  - Boczne: `362621779` (`tertiary`, viaduct `60.53 m` na węźle E), `519307023` (`tertiary`, `26.96 m`), `224014657` (`unclassified`, `17.31 m`).
- **Ograniczenia HGV**: 18 krawędzi S8 `maxaxleload=11.5, toll:hgv=yes`; 9 innych krawędzi `maxaxleload=11.5`. Brak `hgv=no`, `maxweight`, `maxheight`, `maxlength`, `hgv:conditional` na S8. Tylko 2 krawędzie `service` mają `access=no` (`957612906`) / `access=private` (`957612907`). Nośność konkretnych obiektów inżynierskich w terenie: `UNVERIFIED`.
- **Relacje zakazu skrętu (`turn_restrictions.json`)**: `3` (`12093905` `only_straight_on` — `from_way=688393127` poza krawędzią W, więc w KRTG `unmapped=1`; `12093907` i `12093908` `no_left_turn` na łącznicach węzła E).
- **Budowa**: `0` krawędzi `highway=construction` w `roads.graph.json`.

## Ujawnione problemy / uwagi
1. **Powiat 2013 — niezgodność ID między BDOT10k 2024 a LoD1 2024 / LoD2 2017**: `buildings.geojson` ma `lod1=0, lod2=0` z `134`, mimo że archiwa `2013_lod1_2024.zip` i `2013_lod2_gml.zip` zawierają wszystkie 4 godła (`N-34-106-C-b-1-3/1-4/3-1/3-2`, 400 KB–1,1 MB każde). Przyczyna: BDOT10k 2024 używa UUIDv1 (`11977659-b017-11ef-...`), a CityGML 2013 używa starych ID (`ID-2013-2ED37452-...`), więc join po `buildingId` w `tools/worldgen/buildings.py` daje 0 dopasowań i wszystkie budynki dostają `bdot10k_storeys` (128) lub `default` (6). Do decyzji lidera: osobne zadanie na fallback przestrzenny w `buildings.py` dla powiatu 2013.
2. **Spójność dróg (`road_consistency_qa.json`)**: `6` przypadków, `0` na trasie (`lane_blind_end`: 4 poza S8, `marking_off_carriageway`: 1 `P-7b` na `motorway_link 362620648` przy samej krawędzi E `e=1023.94`, `obstacle_in_lane`: 1 na `tertiary 362620662` przy krawędzi W `e=-1023.96`).
3. **Topview `ortho | GLB`**: wygenerowano i obejrzano 6 widoków (`j1_seam_e_interchange`…`j6_tile_s8_overview`). Wszystkie osie S8, łącznice węzła E, 3 pary mostów/wiaduktów (w tym nad rz. Ślina) i szwy E/W pokrywają się z ortofoto GUGiK 2024. Białe hale gospodarcze na południu kafla w ortofoto są w BDOT10k sklasyfikowane jako `budynek gospodarczy` (`shed`).
4. **Odbiór playera Win64**: oczekuje na uzgodnienie z liderem (`import-region.ps1` i `visual-qa.ps1` High clear/overcast nie były uruchamiane). `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-03_route.bytes` (9,9 KB) nie jest commitowany (ADR 0166).

## Walidacja
- `pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`: **75 passed, 2 skipped in 112.38s** (pominięte 2 testy czytające nieistniejące w izolowanym worktree `Data/raw/derived/bialystok-industrial-c/world`).
- Budżet klatek (`streetscape_qa.json`, 11 kamer): najcięższa `route_s0765` → **1 162 080 tris High** (limit 2 000 000), **405 796 tris Low** (limit 600 000).
- Dowody: `artifacts/tile-s8-zambrow-03-s25/` (`WYNIKI.md`, `build_world.log`, `export_route.log`, `pytest_budget.log`, `junctions/j1..j6.jpg`).

## Odtworzenie
```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
& $wgpy tools/worldgen/build_region.py --region s8-zambrow-03 --offline-index
& $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-03 --context --refresh-restrictions
& $wgpy scripts/export-route.py --region s8-zambrow-03
& $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-03 --check-route
& $wgpy tools/worldgen/qa/junction_topview.py --region s8-zambrow-03 --out artifacts/tile-s8-zambrow-03-s25/junctions
& $wgpy -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
