# ADR 1052 — region `s8-zambrow-06`: S8 Jeżewo – Zambrów, odcinek 6

Status: Proposed (agent `tile-s8-zambrow-06-s25`, gałąź `tile-s8-zambrow-06-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, ADR 1051 (`s8-zambrow-05`), plan `Data/Plans/d67-etap8/PLAN.md`.

## Kontekst
Kafel `s8-zambrow-06` należy do etapu 8 planu Podlasia (`d67-etap8`, łańcuch S8, zależność kolejki: `s8-zambrow-05`). Obejmuje dwujezdniowy odcinek drogi ekspresowej S8 w północno-zachodnim narożniku kafla z łącznicami węzła (`motorway_link`), siecią dróg dojazdowych i lokalnych oraz zabudową wiejską (39 węzłów, 36 krawędzi, 166 budynków).

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(-18,-4)`, `EPSG:2180` bbox `[740107, 587007, 742155, 589055]` (2048 × 2048 m), kotwica `(741131.0, 588031.0)`, wysokość kotwicy z NMT `origin.z = 139.76 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`cmd /c rmdir`, dane main nienaruszone). Skopiowano 18/18 plików z `F:\kamion-archiwum\cache-prep\s8-zambrow-06` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2013`, `2002`, `2014`) z weryfikacją SHA-256 i rozmiaru względem `Data/SourceManifests/` (0 błędów). Skopiowano pasujący cache OSM `.pkl` (`bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl`, `101 898 964 B`). Brak `sources.authored.json` (brak pinu roku NMT). Użyto `build_region.py --region s8-zambrow-06 --offline-index` (ADR 0960, margines 32 m).
3. **Powiaty i flagi rejestru:** `teryt_powiat: '2013'`, `teryt_powiat_extra: ['2002', '2014']`. W rejestrze brak flag `rail` i `water` — nie modyfikowano `tools/worldgen/regions.py` (poza zakresem oddania).
4. **Odbiór Win64 poza tym krokiem:** import Win64 oraz visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem — odbiór playera **oczekujący**. Plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-06_route.bytes` (`5.3 KB`) został wygenerowany lokalnie przez `build_world`/`export-route`, ale nie jest commitowany (zgodnie z ADR 0166 i zakresem oddania).

## Dane, styki NMT i audyt OSM
- **NMT (`wave-offline-nmt-s8-zambrow-06`, 2025, `PL-EVRF2007-NH`):** 4 arkusze: `N-34-106-C-a-4-1` (`2025-05-01`, `blad_sr_wys=0.04`), `N-34-106-C-a-4-2` (`2025-05-20`, `0.07`), `N-34-106-C-a-4-3` (`2025-05-01`, `0.04`), `N-34-106-C-a-4-4` (`2025-05-20`, `0.07`). Brak konfliktu roczników (wszystkie z maja 2025). `heightmap_2049.r16`: `2049×2049`, `missing_samples=0`, `min=128.95 m`, `mean=136.075 m`, `max=144.73 m`, `offset_m=127.0`, `span_m=19.0`, `quantisation_step_mm=0.2899`, sha256 `c589305c821bd014f308f374f9cbea1c295221bd01ef1a63cb252db61179abea`.
- **Gradienty i nakładanie NMT:** `|dz/dx|` p50 `0.0200 m`, p99 `0.2000 m`, max `1.6001 m` (przy `740777.0, 588986.0`); `|dz/dy|` p50 `0.0200 m`, p99 `0.2201 m`, max `1.6398 m` (przy `741704.0, 588218.0`). Wszystkie 6 par arkuszy ASC ma `0` wspólnych ważnych komórek w strefie nakładania (arkusze przylegają bez pokrywania się). Na szwach z `s8-zambrow-05` i `s8-zambrow-07` w `Data/Plans/d67-etap8/rzędne-szwów.csv` różnica rzędnych wynosi `0.0 m`.
- **ORTO (`wave-offline-orto-s8-zambrow-06`, RGB 0,25 m, `2024-05-27`):** `8192×8192`, `missing_pixels=0 / 67 108 864`, `EPSG:2180`, sha256 `a8315a903cb5720d58203c5950427dbf2415ece3a8c15a31790b0cd6c9f0e5a0`.
- **Zakres OSM (`osm_extract.BBOX_WGS84`):** `(22.19, 52.96, 23.65, 53.66)` obejmuje w pełni `tile+200m` `(22.58421, 53.09147) – (22.62255, 53.11455)`.
- **Sieć drogowa (`roads.graph.json`):** 39 węzłów, 36 krawędzi, `8 771.8 m` (`motorway`: 4 / `1 044.7 m`; `motorway_link`: 3 / `434.3 m`; `unclassified`: 5 / `3 880.2 m`; `service`: 14 / `1 283.9 m`; `residential`: 6 / `1 131.9 m`; `tertiary`: 4 / `996.8 m`); 18 węzłów brzegowych.
- **Mosty / wiadukty:** `0` obiektów mostowych/wiaduktowych w grafie i w rdzeniu kafla. W buforze `+200 m` na północ surowy PBF wykrywa 2 wiadukty S8 (`519311367`, `519311368`, `bridge=viaduct`, `layer=1`, `in_core=false`), które należą do sąsiedniego kafla `s8-zambrow-05` (ADR 1051).
- **HGV, zakazy, budowa, kolej i woda (`podlaskie-261108.osm.pbf`, bufor +200 m):**
  - Brak `hgv=no`, `maxweight`, `maxheight`, `maxlength`, `maxwidth` w całym grafie kafla. `maxaxleload=11.5` na 8 krawędziach (4 `motorway` S8 + 4 `tertiary`); `toll:hgv=yes` na 4 krawędziach `motorway` S8 (`authored_override` `s8-etoll-mainline-to-choroszcz-dp2287b`). Rzeczywista nośność i aktualne ograniczenia pozostają `UNVERIFIED`.
  - `0` relacji `type=restriction` (`turn_restrictions.json`, bez zmian po `--refresh-restrictions`).
  - `0` dróg `construction`/`proposed`, `0` dróg z `fixme` i `0` obiektów `railway` w `tile+200m`.
  - Woda w surowym PBF: `11` bezimiennych obiektów w rdzeniu (`stream`: 4, `drain`: 4, `natural=water`: 3). W rejestrze `water` nie jest włączone (`water chunks: []` w `world_manifest.json`); uwaga do decyzji lidera dla kolejnych fal.
- **Budynki:** 166 (`gugik_lod1_2024`: 101, `bdot10k_storeys`: 52, `default`: 13; źródło obrysu: `bdot10k`: 153, `osm`: 13). W `world`: `shed`: 118, `house`: 33, `office`: 15 (`biurowiec`: 14, `pawilon`: 1), `docks`: 0, `lod1_house_openings`: 494.

## Szwy planu i trasa dwukierunkowa
- `s8-zambrow-05 → s8-zambrow-06` (N, tam): plan `(740545.349486, 589055.000000)` vs graf `(740545.349000, 589055.000000)`, Δ=`0.000486 m`, `way=561339957`, `motorway S8`, `oneway=yes`, `lanes=3`, `maxspeed=120`, `turn:lanes=through|through|slight_right`. Zgodne z ADR 1051 (`s8-zambrow-05`).
- `s8-zambrow-05 → s8-zambrow-06` (N, powrót): plan `(740577.835581, 589055.000000)` vs graf `(740577.836000, 589055.000000)`, Δ=`0.000419 m`, `way=561339956`, `motorway S8`, `oneway=yes`, `lanes=3`, `maxspeed=120`, `turn:lanes=||merge_to_left`. Zgodne z ADR 1051 (`s8-zambrow-05`).
- `s8-zambrow-06 → s8-zambrow-07` (W, tam): plan `(740107.000000, 588809.716665)` vs graf `(740107.000000, 588809.717000)`, Δ=`0.000335 m`, `way=519311366`, `motorway S8`, `oneway=yes`, `lanes=2`, `maxspeed=120`.
- `s8-zambrow-06 → s8-zambrow-07` (W, powrót): plan `(740107.000000, 588788.830012)` vs graf `(740107.000000, 588788.830000)`, Δ=`0.000012 m`, `way=561339954`, `motorway S8`, `oneway=yes`, `lanes=2`, `maxspeed=120`.
- Łączność skierowana w obu kierunkach na S8 (`motorway`):
  - `tam (05→07)`: OK, `502.956 m`, 3 węzły, 2 odcinki (`561339957 → 519311366`).
  - `powrót (07→05)`: OK, `541.723 m`, 3 węzły, 2 odcinki (`561339954 → 561339956`).
- `seam_tapers` względem `s8-zambrow-05` (`roads_qa.json`):
  - `w561339957` (tam): `axis_offset_m=0.006`, `width_other=13.5`, `width_own=13.5`, `width_seam=13.5`, `step_m=0.006`.
  - `w561339956` (powrót): `axis_offset_m=0.338`, `width_other=12.532`, `width_own=12.75`, `width_seam=12.641`, `step_m=0.446`, `length_m=44.63`.
- `build_world --check-route`: OK (3 węzły, exit 0). `export-route.py`: `252 points, 503 m` → `Data/Regions/s8-zambrow-06/route_start.json`.

## Wyniki `build_world`, QA i testy
- `build_world.py --region s8-zambrow-06 --context --refresh-restrictions`: exit 0, `924.2 s` (slot `heavy` `1/5` zajęty i zwolniony).
- Chunki: 64 GLB High (`364.76 MiB`), 64 GLB Low (`107.54 MiB`); `far_field`: High `3.25 MiB` (`48 791` tris), Low `0.25 MiB` (`4 781` tris); `instances_*.json`: 64 pliki (`12.82 MiB`).
- Kamery kontrolne (8): `route_s0084`, `route_s0251`, `route_s0419`, `ortho_tile`, `edge-west`, `edge-east`, `edge-south`, `edge-north`.
- `terrain_walls_qa.json`: `count=0`, `max_m=0.0`, `p99_m=0.0` (`verge_strips`: `max_m=0.525`, `steep_grass=2`).
- `road_consistency_qa.json`: `4` przypadki (`on_route={}`, `0` na trasie): `lane_blind_end=3` (`w957627991`, `w1124144668`, `w522575802`), `marking_off_carriageway=1` (`w362621784`, `P-7b`, `e=-1023.93, n=807.41` przy krawędzi zachodniej).
- `road_clearance`: `checked=69 280`, `shifted=56`, `shifted_lowered=20`, `removed=16`, `violations_after=0`.
- `mesh_budget.frame_estimate` (`streetscape_qa.json`, szacunek generatora przed renderem w Unity):
  - High max: `606 075` tris (`route_s0251`, `55 mats`) — poniżej hipotezy `1.5–2 mln` z `docs/06` §6.
  - Low max: `214 335` tris (`route_s0251`, `55 mats`) — poniżej hipotezy `400–600 tys.` z `docs/06` §6.
  - Uwaga: kategoria `water` w `frame_estimate` podaje `19 163` tris w High (`0` w Low) mimo braku chunków wody w `world_manifest.json` (do weryfikacji przy odbiorze).
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **75 passed, 2 skipped** w `196.08 s`.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` i `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. Do obejrzenia na renderze/w przejeździe: `marking_off_carriageway` (`P-7b`) na zachodniej krawędzi (`e=-1023.93, n=807.41`, `w362621784`) oraz `seam_tapers` na `w561339956` (`step_m=0.446 m` z `s8-zambrow-05`).
3. Rozważyć włączenie flagi `water` w rejestrze w kolejnych falach (11 bezimiennych obiektów `stream`/`drain`/`natural=water` w rdzeniu PBF).
4. Zestawienie szwu z `s8-zambrow-07` po jego zbudowaniu oraz przejazd zestawem po S8 w obu kierunkach pozostają `UNVERIFIED`.
