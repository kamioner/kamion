# ADR 1051 — region `s8-zambrow-05`: S8 Jeżewo – Zambrów, odcinek 5

Status: Proposed (agent `tile-s8-zambrow-05-s25`, gałąź `tile-s8-zambrow-05-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0210, ADR 0960, plan `Data/Plans/d67-etap8/PLAN.md`.

## Kontekst
Kafel `s8-zambrow-05` należy do etapu 8 planu Podlasia (`d67-etap8`, łańcuch S8, zależność kolejki: `s8-zambrow-04`). Obejmuje dwujezdniowy odcinek drogi ekspresowej S8 wraz z węzłem/łącznicami po wschodniej stronie, 6 odcinkami mostowymi/wiaduktowymi, wodami powierzchniowymi (ADR 0210) i rozproszoną zabudową wiejską (62 węzły, 62 krawędzie, 69 budynków).

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(-18,-3)`, `EPSG:2180` bbox `[740107, 589055, 742155, 591103]` (2048 × 2048 m), kotwica `(741131.0, 590079.0)`, wysokość kotwicy z NMT `origin.z = 126.99 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`cmd /c rmdir`, dane main nienaruszone; samo worktree rezyduje na `D:\kamion-wt\tile-s8-zambrow-05-s25`). Skopiowano 18/18 plików z `F:\kamion-archiwum\cache-prep\s8-zambrow-05` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2002`, `2013`, `2014`) z weryfikacją SHA-256 i rozmiaru względem `Data/SourceManifests/` (0 błędów). Brak `sources.authored.json` (brak pinu roku NMT). Użyto `build_region.py --region s8-zambrow-05 --offline-index` (ADR 0960, margines 32 m).
3. **Powiaty i woda:** `teryt_powiat: '2002'`, `teryt_powiat_extra: ['2013']` (powiat `2014` wyłącznie do otoczenia `far_field`). Woda włączona (`water.enabled: true`, ADR 0210).
4. **Odbiór Win64 poza tym krokiem:** import Win64 oraz visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem — odbiór playera **oczekujący**. Plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-05_route.bytes` został wygenerowany lokalnie przez `export-route.py`, ale nie jest commitowany (zgodnie z ADR 0166 i zakresem oddania).

## Dane, styki NMT i audyt OSM
- **NMT (`wave-offline-nmt-s8-zambrow-05`, 2025, `PL-EVRF2007-NH`):** 4 arkusze `N-34-106-C-a-2-3` (`2025-05-01`), `N-34-106-C-a-2-4` (`2025-05-20`), `N-34-106-C-a-4-1` (`2025-05-01`), `N-34-106-C-a-4-2` (`2025-05-20`). Brak konfliktu roczników (wszystkie z maja 2025). `heightmap_2049.r16`: `2049×2049`, `missing_samples=0`, `min=121.46 m`, `mean=128.814 m`, `max=146.39 m`, `offset_m=120.0`, `span_m=28.0`, `quantisation_step_mm=0.4273`, sha256 `f3e24499ea0415597b9e053a3dac04169c1018c59198b0e3c561878c6ce42af6`.
- **Gradienty NMT:** `|dz/dx|` p50 `0.0201 m`, p99 `0.2602 m`, max `1.5800 m` (przy `741164, 589070`); `|dz/dy|` p50 `0.0201 m`, p99 `0.3798 m`, max `1.3599 m` (przy `741548, 589251`). Obrócone arkusze PL-1992 przylegają bez wspólnych ważnych komórek w strefie nakładania (`0 valid common cells`). Na szwach z `s8-zambrow-04` i `s8-zambrow-06` w `Data/Plans/d67-etap8/rzędne-szwów.csv` różnica rzędnych wynosi `0.0 m`.
- **ORTO (`wave-offline-orto-s8-zambrow-05`, RGB 0,25 m, `2024-05-27`):** `8192×8192`, `missing_pixels=0 / 67 108 864`, `EPSG:2180`, sha256 `00638fc6455c6c0ef080035121f8d82ff74e1d70fa4b7ea6ae79fb2c5ddff68f`.
- **Zakres OSM (`osm_extract.BBOX_WGS84`):** `(22.19, 52.96, 23.65, 53.66)` obejmuje w pełni `tile+200m` `(22.58574, 53.11096) – (22.62410, 53.13182)`.
- **Sieć drogowa (`roads.graph.json`):** 62 węzły, 62 krawędzie, 12 141,7 m (`motorway`: 21 / 3 432,9 m; `service`: 20 / 2 873,3 m; `unclassified`: 12 / 4 011,6 m; `tertiary`: 5 / 1 244,0 m; `residential`: 2 / 146,9 m; `motorway_link`: 2 / 433,2 m); 13 węzłów brzegowych.
- **Mosty / wiadukty (6 odcinków S8, `layer=1`):**
  - `561329703` (`bridge=yes`, 19,00 m, nad rowem `451343096`) / para powrotna `561329695` (`bridge=yes`, 18,92 m)
  - `519311363` (`bridge=viaduct`, 30,76 m, nad strumieniem `286390218`) / para powrotna `519311364` (`bridge=viaduct`, 31,15 m)
  - `519311367` (`bridge=viaduct`, 51,91 m) / para powrotna `519311368` (`bridge=viaduct`, 55,39 m)
- **HGV, zakazy i stan budowy (`podlaskie-261108.osm.pbf`, bufor +200 m):**
  - Brak `hgv=no`, `maxweight`, `maxheight`, `maxlength`, `maxwidth` w całym grafie kafla. `maxaxleload=11.5` na 21 odcinkach S8 i 5 odcinkach `tertiary`. Rzeczywista nośność obiektów inżynierskich i aktualne ograniczenia pozostają `UNVERIFIED`.
  - 1 relacja `type=restriction` (`turn_restrictions.json`, bez zmian po `--refresh-restrictions`): `12093901` (`no_left_turn`, `hgv_only=false`, `from_way=362620664`, `to_way=362620665`, `via_node=5064018516`).
  - `0` dróg `construction`/`proposed` i `0` dróg z `fixme` w `tile+200m` surowego PBF.
- **Budynki:** 69 (`gugik_lod1_2024`: 48, `bdot10k_storeys`: 18, `default`: 3; źródło obrysu: `bdot10k`: 66, `osm`: 3). W `world`: `shed`: 46, `house`: 19, `office`: 4, `docks`: 0.
- **Woda (`water_sources.json` / `water_qa.json`):** `OT_PTWP_A`: 3, `OT_SWRS_L`: 3, OSM areas: 6, OSM lines: 5; `water_qa`: 6 zbiorników/cieków w planie wody (`water carve`: `bed_nodes=7532`, `bed_lowered_m_max=2.1 m`, `bank_nodes_lowered=11906`, `lip_nodes_raised=1564`, `water_nodes_kept_by_road=36`).

## Szwy planu i trasa dwukierunkowa
- `s8-zambrow-04 → s8-zambrow-05` (E, tam): plan `(742155.000000, 589601.113006)` vs graf `(742155.000000, 589601.113000)`, Δ=`0.000006 m`, `way=1295381781`, `motorway S8`, `oneway=yes`, `lanes=3`, `maxspeed=120`.
- `s8-zambrow-04 → s8-zambrow-05` (E, powrót): plan `(742155.000000, 589582.494629)` vs graf `(742155.000000, 589582.495000)`, Δ=`0.000371 m`, `way=561329712`, `motorway S8`, `oneway=yes`, `lanes=2`, `maxspeed=120`.
- `s8-zambrow-05 → s8-zambrow-06` (S, tam): plan `(740545.349486, 589055.000000)` vs graf `(740545.349000, 589055.000000)`, Δ=`0.000486 m`, `way=561339957`, `motorway S8`, `oneway=yes`, `lanes=3`, `maxspeed=120`.
- `s8-zambrow-05 → s8-zambrow-06` (S, powrót): plan `(740577.835581, 589055.000000)` vs graf `(740577.836000, 589055.000000)`, Δ=`0.000419 m`, `way=561339956`, `motorway S8`, `oneway=yes`, `lanes=3`, `maxspeed=120`.
- Łączność skierowana w obu kierunkach na S8:
  - `tam (04→06)`: OK, `1735.74 m`, 11 węzłów, 10 odcinków `motorway`.
  - `powrót (06→04)`: OK, `1697.16 m`, 12 węzłów, 11 odcinków `motorway`.
- `build_world --check-route`: OK (11 węzłów, exit 0). `export-route.py`: 869 pkt, `1737 m` → `Data/Regions/s8-zambrow-05/route_start.json`.

## Wyniki `build_world`, QA i testy
- `build_world.py --region s8-zambrow-05 --context --refresh-restrictions`: exit 0, `776.5 s` (slot `heavy` zajęty i zwolniony).
- Chunki: 64 GLB High (`381.43 MiB`), 64 GLB Low (`113.79 MiB`); `far_field`: High `3.17 MiB`, Low `0.29 MiB`; `instances_*.json`: 64 pliki (`10.08 MiB`).
- Kamery kontrolne (11): `route_s0145`, `route_s0434`, `route_s0723`, `route_s1013`, `route_s1302`, `route_s1591`, `ortho_tile`, `edge-west`, `edge-east`, `edge-south`, `edge-north`.
- `terrain_walls_qa.json`: `count=0`, `max_m=0.0`, `p99_m=0.0` (`verge_strips`: max `0.273 m`, `steep_grass=2`).
- `road_consistency_qa.json`: `8` przypadków (`on_route={}`, 0 na trasie): `furniture_in_lane=3` (`w1295381780`, `e=863.32..868.08, n=-503.49..-503.82`), `lane_blind_end=2` (`w1124144668`, `w1037367916`), `obstacle_in_lane=3` (`w1195205549`, `w1295381780` przy `s=1730.5, 1732.5`).
- `mesh_budget.frame_estimate` (szacunek generatora, przed renderem w Unity):
  - High max: `1 118 177` tris (`route_s0145`, 52 materiały) — poniżej hipotezy `1.5–2 mln` z `docs/06` §6.
  - Low max: `422 193` tris (`route_s0145`, 52 materiały) — w zakresie hipotezy `400–600 tys.` z `docs/06` §6.
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **75 passed, 2 skipped** w `104.59 s`.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` i `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. Do obejrzenia na renderze/w przejeździe: 3 przypadki `furniture_in_lane` (`e=863.3..868.1, n=-503.5..-503.8`) oraz 2 przypadki `obstacle_in_lane` (`s=1730.5, 1732.5`) na `c:w1295381780:12003519558-2349144993` (zgłoszone z `on_route: false`, ale dotyczą łańcucha S8).
3. Rzeczywista nośność 6 odcinków mostowo-wiaduktowych S8, aktualne ograniczenia przy łącznicy `362620664/362620665` oraz przejazd zestawem po szwach z `s8-zambrow-04` i `s8-zambrow-06` pozostają `UNVERIFIED`.
4. Dodać kontrolne porównanie rzędnych na stykach z sąsiadami `04` i `06` przy budowie zestawu etapu 8.
