# ADR 1058 — region `s8-zambrow-12`: S8 Jeżewo – Zambrów, odcinek 12

Status: Proposed (agent `tile-s8-zambrow-12-s25`, gałąź `tile-s8-zambrow-12-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, plan `Data/Plans/d67-etap8/PLAN.md`.

## Kontekst
Kafel `s8-zambrow-12` należy do etapu 8 planu Podlasia (`d67-etap8`, łańcuch S8, zależność kolejki: `s8-zambrow-11`).
Przez południowo-wschodnią część kafla przebiegają obie jezdnie drogi ekspresowej S8 (`motorway`, `ref=S8`, `lanes=2`,
`oneway=yes`, `maxspeed=120`, `maxaxleload=11.5`, `surface=asphalt`): `461135564` + `743438927` w stronę Zambrowa
(**1 405,850 m**) oraz `743438926` + `543208459` w stronę Jeżewa (**1 371,450 m**). Łącznie **2 777,30 m** jezdni S8.
W kaflu znajduje się 124 węzłów grafu, 145 krawędzi (**21,05 km** dróg), 713 budynków oraz 1 wiadukt drogi `tertiary`
(`way 368653272`, 119,071 m, `layer=1`) nad S8 przy południowym szwie.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(-23,-5)`, `EPSG:2180` bbox `[729867, 584959, 731915, 587007]`
   (2048 × 2048 m), kotwica `(730891.0, 585983.0)`, wysokość kotwicy z NMT `origin.z = 131,43 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree
   (`[IO.Directory]::Delete`; katalogi main zweryfikowane jako nienaruszone; pozostałe junctiony nietknięte). Skopiowano
   15/15 plików z `F:\kamion-archiwum\cache-prep\s8-zambrow-12` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`,
   BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2014` i `2013`) oraz kesz ekstrakcji OSM
   `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` (101 898 964 B) z main do prywatnego `Data/raw/derived`.
   Weryfikacja SHA-256 i rozmiarów względem `Data/SourceManifests/`: **15/15 matched, 0 mismatches**
   (`artifacts/tile-s8-zambrow-12-s25/staging_sha256.json`). Brak `sources.authored.json` → brak pinu NMT (ADR 0209);
   użyto `build_region.py --region s8-zambrow-12 --offline-index` (ADR 0960, margines 32 m). `ingest.py` zwrócił
   oczekiwany `exit=1` (`accepted offline index; run build_region.py --offline-index`).
3. **Powiaty:** `teryt_powiat: '2014'` (kafel i `far_field`); powiat `2013` wyłącznie w `far_field` (bufor ±4200 m),
   zgodnie z `paczki-powiatowe.csv`.
4. **Brak importu Win64 w tym kroku:** import Win64 i visual-qa High (`clear` + `overcast`, przed/po) oczekują na
   uzgodnienie z liderem. Plik KRTG v2 `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-12_route.bytes`
   (`14 503 B`) wygenerowany lokalnie, niecommitowany (ADR 0166, zakres oddania).

## Dane, styki NMT i audyt OSM
- **NMT (`wave-offline-nmt-s8-zambrow-12`, 2025-05-01, `PL-EVRF2007-NH`):** 4 arkusze `N-34-105-D-b-3-4`,
  `N-34-105-D-b-4-3`, `N-34-105-D-d-1-2`, `N-34-105-D-d-2-1`. `2049×2049`, `missing_samples=0`, zakres `113,24–161,89 m`
  (śr. `135,803 m`, `offset_m=112,0`, `span_m=51,0`, krok kwantyzacji `0,7782 mm`). **NMT rdzeń 0 po kontroli
  `mosaic_nodes` z marginesem 32 m.**
- **Zgodność roczników i SHA-256 na szwach NMT:**
  - `s8-zambrow-11` ↔ `s8-zambrow-12` (E, `x=731915`): wspólne `N-34-105-D-b-4-3` (`05ef6f86…`) i
    `N-34-105-D-d-2-1` (`19e731fc…`) — identyczne SHA i data `2025-05-01`.
  - `s8-zambrow-12` ↔ `s8-zambrow-13` (S, `y=584959`): wspólne `N-34-105-D-d-1-2` (`236c2be1…`) i
    `N-34-105-D-d-2-1` (`19e731fc…`) — identyczne SHA i data `2025-05-01`.
  - **Brak szwu roczników NMT.** Plik `heightmap_2049.r16` sąsiada `s8-zambrow-11` nie był dostępny w tym worktree ani
    w main, dlatego bezpośrednie porównanie kolumn `.r16` nie zostało wykonane (oparte na identycznych SHA arkuszy NMT
    oraz `dz=0,0000 m` na wszystkich 6 węzłach brzegowych grafu).
- **ORTO (`wave-offline-orto-s8-zambrow-12`, RGB 0,25 m, 2024-05-27):** 4 arkusze, `8192×8192`,
  `missing_pixels=0 / 67 108 864`, `EPSG:2180`.
- **Pokrycie i ekstrakt OSM:** PRG `1` (`pokrycie.csv`: NMT `100,0 %`, ORTO `100,0 %`, `0/0/0`). Obwiednia kafla WGS84
  `[22.43319, 53.07952, 22.46519, 53.09879]` i bufor `far_field ±4200 m` `[22.36763, 53.03999, 22.53091, 53.13828]`
  mieszczą się w `osm_extract.BBOX_WGS84` `(22.19, 52.96, 23.65, 53.66)` (`audit_inputs.json`:
  `tile_inside_extract=true`, `farfield_inside_extract=true`).
- **Budynki (713):** obrysy `bdot10k=660`, `osm=53`; źródła wysokości `bdot10k_storeys=656`, `default=57`,
  `gugik_lod1_2024=0`, `gugik_lod2_2017=0` (mimo sparsowania `2014.zip` i `2014_gml.zip`); `p50=4,5 m`, `max=16,5 m`,
  `roof_only=1`.
- **Mosty, tunele, kolej, woda, budowy, HGV (`podlaskie-261108.osm.pbf`, bufor +50 m; `audit_inputs.json`):**
  - **Mosty:** 1 obiekt — wiadukt `tertiary` `way 368653272` (`bridge=viaduct`, `layer=1`, `surface=asphalt`,
    BDOT10k `width_m=6,0 m`, długość `119,071 m`) nad S8 przy południowym szwie (`y≈584975..585086`). Brak mostów na
    głównych osiach S8 (zgodnie z `mosty.csv`). 0 tuneli.
  - **Kolej:** 0 linii kolejowych (zgodne z brakiem flagi `rail` w rejestrze).
  - **Woda:** 6 rowów melioracyjnych (`waterway=ditch`, bez nazwy, `57,59–380,90 m`) i 4 bezimienne stawy
    (`natural=water`, obwód `49,40–182,30 m`); brak rzek (zgodne z brakiem flagi `water` w rejestrze).
  - **Budowy:** 0 `highway=construction`/`proposed`, 0 `landuse=construction`.
  - **HGV / ograniczenia:** 0 `hgv=no`, 0 `maxweight`, 0 `maxheight`, 0 `maxlength`, 0 `maxwidth`. Wszystkie 4 odcinki
    S8 oraz 3 odcinki `tertiary` (`223595149`, `417266583`, `441897732`) mają `maxaxleload=11.5`. Cztery odcinki
    `service` mają `access=no/private` (`148302764`, `148305604` Rynek, `743438940`, `743438942`). 2 relacje
    `type=restriction` (potwierdzone przez `--refresh-restrictions`, nie `hgv_only`, poza S8): `2966419`
    (`only_straight_on`, `223595149→417266583`, via `2324764991`) i `2966423` (`only_right_turn`,
    `223595147→441897732`, via `2324764986`). Dopuszczalność HGV i nośność wiaduktu pozostają **UNVERIFIED**.

## Szwy planu i trasa dwukierunkowa
- **`s8-zambrow-11` ↔ `s8-zambrow-12` (E, `x=731915`, porównanie z zbudowanym grafem `s8-zambrow-11`):**
  - Wszystkie **6/6** dróg przecinających szew (`441007386`, `543208459`, `461135564`, `447977509`, `417266583`,
    `333552563`): **`same_way=True`, `dxy=0,0000 m`, `dz=0,0000 m`**, identyczne `highway`, `lanes`, `oneway`.
  - S8 tam (`461135564`): plan `(731915.000000, 585476.176171)` vs graf `(731915.0, 585476.176)`, `z=147,28 m`,
    `Δ=0,0002 m`.
  - S8 powrót (`543208459`): plan `(731915.000000, 585457.374195)` vs graf `(731915.0, 585457.374)`, `z=147,27 m`,
    `Δ=0,0002 m`.
- **`s8-zambrow-12` ↔ `s8-zambrow-13` (S, `y=584959`; sąsiad `definition_only`):**
  - S8 tam (`743438927`): plan `(730638.220963, 584959.000000)` vs graf `(730638.221, 584959.0)`, `z=148,71 m`,
    `Δ=0,0000 m`.
  - S8 powrót (`743438926`): plan `(730665.750805, 584959.000000)` vs graf `(730665.751, 584959.0)`, `z=148,92 m`,
    `Δ=0,0002 m`.
- **Trasy dwukierunkowe (`routes_bidir.json`):**
  - `tam` (`11→12→13`): 4 węzły, **`1 405,850 m`** (plan `przejazd.csv`: `1 405,850 m`, `Δ=0,000 m`), ways
    `[461135564, 743438927, 743438927]`, `via_epsg2180` → `n6958745284` (`dist=0,000 m`, na ścieżce).
  - `powrót` (`13→12→11`): 4 węzły, **`1 371,450 m`** (plan `przejazd.csv`: `1 371,449 m`, `Δ=0,001 m`), ways
    `[743438926, 743438926, 543208459]`.
  - `build_world --check-route`: **OK (4 węzły)** (przed i po `build_world`).
  - `export-route.py`: `704` pkt, `1 407,33 m`, `maxspeed_kmh=120,0` na całej długości (`route_start.json`).

## Wyniki `build_world`, QA i testy
- `build_world.py --region s8-zambrow-12 --context --refresh-restrictions`: `exit=0` w **`1 814,9 s`** (~30 min,
  pod slotem `heavy 4/5`, zwolniony w `finally`).
- Chunki: **64 GLB High (`496 MiB`) / 64 Low (`194 MiB`)**; `far_field`: High `5 215 032 B` (`74 383` tris,
  `26` pylonów / `25` przęseł), Low `486 320 B` (`8 745` tris); manifest
  `Data/SourceManifests/s8-zambrow-12-far-field.manifest.json`.
- `instances_*.json` (64 pliki): `52 877` wpisów; `road_clearance`: `37 305` sprawdzonych, **`violations_after: 0`**
  (`shifted: 168`, `lowered: 8`, `shifted_lowered: 87`, `removed: 30`, `removed_final: 0`).
- `terrain_walls_qa.json`: `1` ściana `> 0,15 m` (`max 0,214 m`, `j:n13229755005`, `skirt:j:road_asphalt`).
- `road_consistency_qa.json`: `7` przypadków (`lane_blind_end: 2`, `obstacle_in_lane: 5`), **`on_route: {}`**.
  Pięć wpisów `obstacle_in_lane` (`what: "none"`) leży w `n=-1023,83..-1023,97` (0,03–0,17 m od południowej krawędzi
  kafla, na `w1195195091` ×2 i `w743438927` ×3 — efekt obcięcia siatki na szwie S; potwierdzone wizualnie na
  `seam_s_s8_zambrow_13.jpg` oraz przez `route_obstacles.py`: **`colliders 0, visual 0, no-surface 0`** na `1 407 m`).
- KRTG v2: `14 503 B` (`124` węzły, `145` krawędzi, `2` relacje via-node, `0` niezmapowanych; niecommitowany).
- `control_cameras.json`: 14 kamer (`route_s0141`, `route_s0422`, `route_s0703`, `route_s0984`, `route_s1265`,
  `roundabout_01..04_above`, `ortho_tile`, `edge-{west,east,south,north}`).
- Estymacja budżetu klatki (`streetscape_qa.json` `mesh_budget.frame_estimate`; hipotezy `docs/06` §6: High ≤ 1,5–2,0 mln,
  Low ≤ 400–600 tys. tris; do pomiaru w playerze Win64):
  - `route_s0141`: High `1 746 031` / Low `530 149` tris (`materials: 95`)
  - `route_s0422`: High `1 890 481` / Low `552 075` tris (`materials: 78`) — blisko górnej granicy (terrain 858k, trees_lod1 401k)
  - `route_s0703`: High `1 348 278` / Low `371 553` tris (`materials: 74`)
  - `route_s0984`: High `728 749` / Low `219 334` tris (`materials: 58`)
  - `route_s1265`: High `397 479` / Low `119 385` tris (`materials: 24`)
  - `edge-{west,east,south,north}`: High `170 397`–`657 091` / Low `39 246`–`119 338` tris.
- **QA wizualne offline (obejrzane):**
  - `qa_report.py` → `docs/reports/map/s8-zambrow-12_{hillshade_roads,ortho_alignment,roads_confidence,buildings_height_source}.png`
    + `_qa.json`. Na `ortho_alignment.png` oś `Zawadzka` (`offset_median=-5,38 m`) leży wizualnie pośrodku asfaltu
    (artefakt zadrzewienia/drogi gruntowej w klasyfikacji automatycznej).
  - `qa/junction_topview.py` → 6 widoków side-by-side z ortofoto GUGiK 2024 (`seam_e_s8_zambrow_11`,
    `seam_s_s8_zambrow_13`, `viaduct_w368653272_over_s8`, `s8_via_n6958745284`, `restr_n2324764991`,
    `restr_n2324764986`). Wszystkie obejrzane: osie S8 i dróg bocznych na obu szwach dokładnie pokrywają ortofoto.
- **Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py
  tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`):** **`75 passed, 2 skipped` w `154,58 s`** (`exit=0`;
  2 pominięcia z izolacji `Data/raw/derived`).

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`, przed/po) oraz przejazd obu szwów w obie strony w playerze —
   po uzgodnieniu z liderem. Odbiór playera **oczekujący**.
2. Wiadukt `tertiary` `way 368653272` nad S8: na ortofoto 2024 ma rozchylone żebra podporowe typu V/A; generator
   stawia prosty pomost (brak wpływu na skrajnię/przebieg, backlog detalu).
3. Parking przy `restr_n2324764991`/`restr_n2324764986` (`marking_yard`): linie postojowe na prawej części placu
   krzyżują się proceduralnie (widoczne na topview).
4. `buildings`: `0` dopasowań `gugik_lod1_2024` / `gugik_lod2_2017` mimo sparsowania paczek `2014.zip` i `2014_gml.zip`
   (656 z `bdot10k_storeys`, 57 `default`) — do zbadania w osobnym kroku generatora.
5. `lamps`: `rule: 508` (`osm: 0`) — sprawdzić w visual-qa / na orto, czy zamiejska S8 i drogi boczne nie mają
   nadmiarowych latarni (por. ADR 0209).
6. `frame_estimate` dla `route_s0422` (`1 890 481` tris High) i `route_s0141` (`1 746 031`) — zmierzyć w playerze Win64.
7. Pełne porównanie szwu `12/13` (z built `s8-zambrow-13`) oraz bezpośrednie porównanie kolumn `heightmap_2049.r16`
   pary `11/12` po zebraniu kafli w main.
8. Dopuszczalność przejazdu HGV i nośność wiaduktu — **UNVERIFIED**.
