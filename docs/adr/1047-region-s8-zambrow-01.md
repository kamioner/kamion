# ADR 1047 — region `s8-zambrow-01`: S8 Jeżewo – Zambrów, odcinek 1

Status: Proposed (agent `tile-s8-zambrow-01-s25`, gałąź `tile-s8-zambrow-01-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0211, ADR 0960, plan `Data/Plans/d67-etap8/PLAN.md`.

## Kontekst
Kafel `s8-zambrow-01` należy do etapu 8 planu Podlasia (`d67-etap8`, łańcuch S8, zależność kolejki: `s8-12`). Przez
południowo-wschodnią część kafla przebiega dwujezdniowa droga ekspresowa S8 (`highway=motorway`, `ref=S8`, `int_ref=E 67`,
`oneway=yes`, `lanes=2` + 3-pasowy pas zjazdowy `536436343` na parking/MOP w stronę Jeżewa): **1092,443 m** w stronę
Zambrowa i **1039,765 m** w stronę Jeżewa (łącznie `2132,21 m` `motorway`). W północnej części kafla biegnie DK64
(`osm_way=183373471`, `primary`, `ref=64`, `lanes=2`, `oneway=no`, BDOT10k `width_m=6,0 m`). Na południowej krawędzi
obie jezdnie S8 oraz drogi serwisowe przechodzą pod przejściem dla zwierząt (`osm_way=1155388180`, `bridge=yes`,
`man_made=wildlife_crossing`, `tunnel=yes` na drogach pod spodem).

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(-15,-2)`, `EPSG:2180` bbox `[746251, 591103, 748299, 593151]`
   (2048 × 2048 m), kotwica `(747275.0, 592127.0)`, wysokość kotwicy z NMT `origin.z = 122,33 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree
   (`[System.IO.Directory]::Delete`, dane main nienaruszone; pozostałe junctiony nietknięte). Skopiowano 15/15 plików
   z `F:\kamion-archiwum\cache-prep\s8-zambrow-01` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k /
   LoD1 2024 / LoD2 2017 dla powiatów `2002` i `2013`) ze sprawdzeniem rozmiaru i SHA-256 względem `Data/SourceManifests/`
   (`artifacts/tile-s8-zambrow-01-s25/staging_sha256.json`: `matched=15, mismatches=0`). Kesz ekstrakcji OSM
   `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` skopiowano z main do prywatnego `Data/raw/derived`.
   Brak `sources.authored.json` → brak pinu NMT (ADR 0209); użyto `build_region.py --region s8-zambrow-01 --offline-index`
   (ADR 0960, margines 32 m). `sources.authored.json` nie istniał i nie powstał.
3. **Powiaty:** `teryt_powiat: '2002'`, `teryt_powiat_extra: ['2013']`.
4. **Brak importu Win64 w tym kroku:** import Win64 i visual-qa High (`clear` + `overcast`, przed/po) oczekują na
   uzgodnienie z liderem. Wygenerowany lokalnie `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-01_route.bytes`
   (`6,1 KB`, KRTG v2) nie jest commitowany (ADR 0166).

## Dane, styki NMT i audyt OSM
- **NMT (`wave-offline-nmt-s8-zambrow-01`, 2025, `PL-EVRF2007-NH`):** 4 arkusze `N-34-106-C-b-1-2`, `-1-4`, `-2-1`,
  `-2-3` (wszystkie `akt_data=2025-05-20`). `2049×2049`, `missing_samples=0`, zakres `111,01–134,01 m` (śr. `120,691 m`),
  `origin.z=122,33 m`, `slope_deg_p50=2,02°`, `slope_deg_p99=15,02°`.
- **Zgodność roczników i SHA na szwach NMT:**
  - `s8-12` ↔ `s8-zambrow-01` (E, `x=748299`): wspólne `N-34-106-C-b-2-1`, `-2-3` — identyczne SHA i data `2025-05-20`.
    Różnica krawędzi E (`s8-zambrow-01`) vs W (`s8-12`) na `2049` próbkach `heightmap_2049.r16`: `max_abs_m=0,000412 m`,
    `mean_abs_m=0,000150 m`, `p95_abs_m=0,000351 m` (kwantyzacja uint16 r16).
  - `s8-zambrow-01` ↔ `s8-zambrow-02` (S, `y=591103`): wspólne `N-34-106-C-b-1-4`, `-2-3` — identyczne SHA i data `2025-05-20`.
  - **Brak szwu roczników NMT.**
- **ORTO (`wave-offline-orto-s8-zambrow-01`, RGB 0,25 m, 2024-05-27):** 4 arkusze, `8192×8192`,
  `missing_pixels=0 / 67 108 864`, `EPSG:2180`.
- **Zasięg OSM:** kafel WGS84 `[22.682071, 53.127287, 22.71421, 53.146615]` i bufor far_field ±4200 m
  `[22.616241, 53.08763, 22.780203, 53.18623]` wewnątrz `osm_extract.BBOX_WGS84` `[22.19, 52.96, 23.65, 53.66]`
  (`audit_inputs.json`: `tile_inside_extract=true`, `farfield_inside_extract=true`).
- **Graf i budynki:** `65` węzłów, `61` krawędzi (`11 925,71 m`: `motorway 2132,21`, `primary 1441,41`,
  `residential 3073,22`, `service 1003,58`, `tertiary 1162,12`, `unclassified 3113,18`); `227` budynków (`190`
  `gugik_lod1_2024`, `15` `bdot10k_storeys`, `22` `default`; `207` BDOT10k, `20` OSM).
- **Mosty, tunele, woda, kolej, budowy, ograniczenia HGV (`podlaskie-261108.osm.pbf`, bufor +50 m; `audit_inputs.json`):**
  - **Mosty / przejście dla zwierząt:** 1 obiekt `bridge=yes`: `way=1155388180` (`man_made=wildlife_crossing`,
    `name="Przejście dla zwierząt"`, `354,14 m` w buforze). Pod nim 4 drogi z `tunnel=yes`: S8 `543211019` (`68,28 m`),
    S8 `543211021` (`68,0 m`), `tertiary` `543211017` (`76,2 m`), `unclassified` `532055655` (`75,3 m`).
  - **Woda:** `14` odcinków `waterway` (`stream` + `ditch`, w tym 5 przepustów `tunnel=culvert`). Rejestr kafla nie ma flagi `water`.
  - **Kolej / budowy:** `0` `railway`, `0` `highway=construction`/`proposed`, `0` `landuse=construction`.
  - **HGV / prędkości / opłaty:** wszystkie 10 odcinków S8 mają `maxaxleload=11.5`, `maxspeed=120`, `maxspeed:hgv=80`,
    `maxspeed:bus=80`, `maxspeed:trailer=80`, `toll:hgv=yes`, `toll:bus=yes`; brak `hgv=no`, `maxweight`, `maxheight`,
    `maxlength`. DK64 (`183373471`): `maxaxleload=10`, brak tagu `maxspeed` (domyślne 50 km/h).
  - **Relacje skrętu (`turn_restrictions.json`):** 1 relacja `12093918` (`only_straight_on`, `from_way=692277642`,
    `to_way=183373471`, `via_node=6498328075`, `hgv_only=false` — na DK64, poza trasą S8; w KRTG v2 `unmapped: 1`).
  - Rzeczywiste zakazy/nośność konstrukcji poza tagami OSM pozostają **UNVERIFIED**.

## Szwy planu i przejazd dwukierunkowy
- **Szew E `s8-12` ↔ `s8-zambrow-01` (`x=748299`):** `9/9` dróg brzegowych zgodnych z grafem `s8-12` (ten sam `osm_way`,
  `x`, `y`, `z_terrain`).
  - S8 do Zambrowa (`957612911`): plan `(748299.0, 591452.114534)` vs graf `(748299.0, 591452.115)`, `z=128,08 m`,
    `dx=dy=dz=0,000 m` względem `s8-12`.
  - S8 do Jeżewa (`536436347`): plan `(748299.0, 591439.658683)` vs graf `(748299.0, 591439.659)`, `z=128,04 m`,
    `dx=dy=dz=0,000 m` względem `s8-12`.
  - **Rozbieżność na drodze równoległej `way=536436345`** (`service`, `lanes=1`, `oneway=yes`, `y=591431.511`):
    w `s8-zambrow-01` dopasowała się do BDOT10k `droga ekspresowa` (`width_m=10,7 m`, `dist_m=3,26 m`), a w `s8-12` do
    `droga wewnętrzna` (`width_m=4,0 m`, `dist_m=0,68 m`). Na widoku `seam_e_s8-12.jpg` widać z tego powodu szeroką
    asfaltową „bulwę” z trójkątem P-21 przy wschodnim szwie — do jawnego `authored_override` szerokości `4,0 m`.
- **Szew S `s8-zambrow-01` ↔ `s8-zambrow-02` (`y=591103`):** `s8-zambrow-02` jest jeszcze `definition_only`.
  - S8 do Zambrowa (`543211019`, `tunnel=yes`): plan `(747264.205003, 591103.0)` vs graf `(747264.205, 591103.0)`,
    `z=133,33 m`, Δ vs plan `0,0000 m`.
  - S8 do Jeżewa (`543211021`, `tunnel=yes`): plan `(747315.577926, 591103.0)` vs graf `(747315.578, 591103.0)`,
    `z=133,23 m`, Δ vs plan `0,0001 m`.
- **Trasa dwukierunkowa w grafie `roads.graph.json`:**
  - `s8-12 → s8-zambrow-02` (Zambrów): `1092,443 m` (`957612911` → `251431126` → `543211019`).
  - `s8-zambrow-02 → s8-12` (Jeżewo): `1039,765 m` (`543211021` → `543211020` → `522579090` → `536436343` → `536436347`).
  - `build_world --check-route`: **trasa OK (4 węzły)**. `export-route`: `547` pkt, `1093 m`.

## Wyniki `build_world`, QA i testy
- `build_world.py --region s8-zambrow-01 --context --refresh-restrictions`: exit 0 w **`557,6 s`** pod slotem `heavy`
  (`2/5`, zwolniony w `finally`).
- Chunki: `64` GLB (`409 MiB` High / `145 MiB` Low); `far_field`: `52 436` High / `5 527` Low tris
  (manifest `Data/SourceManifests/s8-zambrow-01-far-field.manifest.json`).
- `road_clearance`: `43 886` sprawdzonych, `violations_after: 0` (`shifted: 79`, `shifted_lowered: 38`, `removed: 24`,
  `removed_final: 0`).
- `terrain_walls_qa.json`: `0` ścian > `0,15 m` (max `0,0 m`; `verge_strips`: max `1,143 m`, `3` skirt / `10` steep_grass).
- `road_consistency_qa.json`: `2` przypadki `lane_blind_end` (`w1479669274`, `w1195188212`→`w543211023`), **`on_route: {}`**.
- `route_obstacles.py --tiles s8-zambrow-01`: `1092 m` — **`0` colliders, `0` visual, `0` no-surface**.
- `tunnel0` (ADR 0211, przejście dla zwierząt): `footprint_m2: 2829`, `clearance_m: 4,7`, `cover_m: [-0,66, 3,88]`,
  `thin_cover_nodes: 655`, `nodes_lowered: 1639` (`max_drop_m: 5,67`), `culled.instances.lamp: 2`.
- Estymacja budżetu klatki (`streetscape_qa.json` `mesh_budget.frame_estimate`):
  - `route_s0137`: High `1 076 313` / Low `302 315` tris
  - `route_s0410`: High `1 277 788` / Low `317 842` tris (max)
  - `route_s0683`: High `681 461` / Low `198 499` tris
  - `route_s0956`: High `460 133` / Low `164 424` tris
  - `edge-{west,east,south,north}`: High `289 365–786 417` / Low `54 950–155 313` tris
  (wszystkie poniżej hipotez `docs/06` §6: High ≤ 1,5–2,0 mln, Low ≤ 400–600 tys. tris).
- **QA wizualne offline (`junction_topview.py`, `qa_report.py` — wszystkie 8 obrazów obejrzane):**
  - `seam_e_s8-12.jpg`: obie jezdnie S8 w osiach ortofoto; zdiagnozowano szerokie dopasowanie BDOT (`10,7 m`) dla `service` `536436345` przy szwie E.
  - `seam_s_s8-zambrow-02_tunnel0.jpg`: obie jezdnie S8 oraz północna i środkowa serwisowa wchodzą do portali przejścia dla zwierząt; **pokrywa `tunnel0` wystaje nieznacznie poza południową krawędź kafla (`y=591103`)** i jest częściowo szara (`bridge_concrete`).
  - `s8_mop_exit_536436343.jpg`: pas 2→3 na S8 do Jeżewa zgodny z ortofoto; równoległa serwisówka gruntowa poprawna.
  - `dk64_n1900413394.jpg`: skrzyżowanie DK64 zgodne z ortofoto.
  - `docs/reports/map/s8-zambrow-01_ortho_alignment.png`: czerwona oś OSM na DK64 pokrywa się z jezdnią na wszystkich 3 kadrach (automatyczne odchylenia `+2,56 / -4,75 / +4,50 m` wynikają z cieni drzew i zjazdu).
- **Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`):**
  **`75 passed, 2 skipped` w `98,61 s`**.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`, przed/po) oraz przejazd zestawem po obu szwach (szczególnie przez `tunnel0`) — po uzgodnieniu z liderem. Odbiór playera **oczekujący**.
2. **`tunnel0` na szwie S (`y=591103`):** pokrywa przejścia dla zwierząt wystaje trójkątem poza krawędź kafla i ma `thin_cover_nodes=655` (`cover_m min=-0,66`). Wymaga łączonego odbioru z `s8-zambrow-02` i ewentualnego przycięcia pokrywy na szwie oraz dosypania zieleni.
3. **`service` `way=536436345` na szwie E (`x=748299`):** rozjazd BDOT `10,7 m` vs `4,0 m` w `s8-12` — dodać `authored_override` szerokości `4,0 m` dla spójności szwu.
4. `water` — w buforze +50 m jest `14` odcinków `waterway` (`stream` + `ditch`); sprawdzić przy odbiorze czy potrzebna flaga `water` w rejestrze.
5. `turn_restrictions.json`: relacja `12093918` na DK64 (`unmapped: 1` w KRTG v2) — sprawdzić, jeśli trasa zostanie rozszerzona o DK64.
6. `maxspeed` dla DK64 (`183373471`) = domyślne `50 km/h` (brak tagu w OSM); weryfikacja oznakowania w terenie **UNVERIFIED**.
