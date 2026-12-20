# ADR 1048 — region `s8-zambrow-02`: S8 Jeżewo – Zambrów, odcinek 2

Status: Proposed (agent `tile-s8-zambrow-02-s25`, gałąź `tile-s8-zambrow-02-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0211, ADR 0960, plan `Data/Plans/d67-etap8/PLAN.md`.

## Kontekst
Kafel `s8-zambrow-02` należy do etapu 8 planu Podlasia (`d67-etap8`, łańcuch S8, zależność kolejki: `s8-zambrow-01`). Obejmuje 1,06 km jezdni głównej S8 w stronę Zambrowa (1,12 km w stronę Jeżewa), w tym fragment przejścia/tunelu pod obiektem na szwie północnym z `s8-zambrow-01` oraz 4 łącznice zachodniego węzła przy szwie z `s8-zambrow-03`.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(-15,-3)`, `EPSG:2180` bbox `[746251, 589055, 748299, 591103]` (2048 × 2048 m), kotwica `(747275.0, 590079.0)`, wysokość kotwicy z NMT `origin.z = 123,86 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` (`cmd /c rmdir`), utworzono prywatne katalogi i potwierdzono izolację (`C:\Users\matma\Documents\Claude\kamion\Data\raw\derived\s8-zambrow-02` nie istnieje). Skopiowano 15/15 plików z `F:\kamion-archiwum\cache-prep\s8-zambrow-02` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2013` i `2002`). Weryfikacja rozmiaru i SHA-256 względem `Data/SourceManifests/`: `ok=15, bad=0, extra=[]` (`artifacts/tile-s8-zambrow-02-s25/staging_sha256.json`). Brak `sources.authored.json` (nie wymaga pinu NMT); `ingest.py` zgodnie z projektem odrzuca zaakceptowany indeks offline i wskazuje `build_region.py --region s8-zambrow-02 --offline-index` (ADR 0960, margines 32 m).
3. **Powiaty i flagi rejestru:** `teryt_powiat: '2013'` (wysokomazowiecki) + `teryt_powiat_extra: ['2002']` (białostocki). Brak flag `rail`/`water` w `tools/worldgen/regions.py` zgodny z brakiem obiektów kolejowych i wodnych w buforze kafla.
4. **Brak importu Win64 w tym kroku:** import Win64 i visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem. Wygenerowany plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-02_route.bytes` (`4713 B`) nie jest commitowany (zgodnie z ADR 0166 i zakresem oddania).
5. **Zakres oddania:** zaktualizowane `Data/Regions/s8-zambrow-02/`, `Data/SourceManifests/s8-zambrow-02-far-field.manifest.json`, ten ADR 1048 i `STATUS.md`. Bez zmian w `game/ProjectSettings/`, `game/Packages/`, `.asmdef` ani `tools/worldgen/regions.py`.

## Dane, styki NMT/ORTO i audyt OSM
- **NMT (`wave-offline-nmt-s8-zambrow-02`, 2025-05-20, `PL-EVRF2007-NH`, 1,00 m):** 4 arkusze `N-34-106-C-b-1-4`, `C-b-2-3`, `C-b-3-2`, `C-b-4-1`. Mozaika `2049×2049`, `missing_samples=0`, zakres `115,18–133,86 m` (śr. `123,727 m`), `offset_m=114,0`, `span_m=21,0`, krok kwantyzacji `0,3204 mm`.
- **ORTO (`wave-offline-orto-s8-zambrow-02`, 2024-05-27, RGB 0,25 m):** te same 4 godła. Mozaika `8192×8192`, `missing_pixels=0 / 67 108 864`, `EPSG:2180`.
- **Zgodność roczników i SHA na szwach:**
  - Z `s8-zambrow-01` (N, `y=591103`): 2 wspólne godła (`N-34-106-C-b-1-4`, `C-b-2-3`). NMT `2025-05-20` identyczne SHA (`e918a62d3987`, `a17f0f9501a7`); ORTO `2024-05-27` identyczne SHA (`8a91be94ec14`, `59f4b41f2007`).
  - Z `s8-zambrow-03` (W, `x=746251`): 2 wspólne godła (`N-34-106-C-b-1-4`, `C-b-3-2`). NMT `2025-05-20` identyczne SHA (`e918a62d3987`, `45a006078258`); ORTO `2024-05-27` identyczne SHA (`8a91be94ec14`, `ba281cfeac0d`).
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń `[22.6805, 53.10986, 22.71262, 53.12729]` oraz bufor ±4200 m `[22.6147, 53.07409, 22.77859, 53.163]`.
- **Budynki:** `112` (`bdot10k`: 102, `osm`: 10; `bdot10k_storeys`: 101, `gugik_lod1_2024`: 1, `default`: 10; wys. `4,50–10,50 m`, śr. `5,42 m`). W `world`: `shed`: 76, `house`: 26, `office`: 10, `docks`: 0 (`house_roofs`: `gable:lod1`: 10, `gable:lod1+multi`: 8, `hip:lod1`: 8; `lod1_house_openings`: 550, `fallback_mat`: 9).
- **Mosty, tunele, budowy, HGV (cache OSM, bufor +50 m):**
  - `0` mostów (`bridges=[]`).
  - `0` aktywnych `construction`, `0` `proposed`.
  - **`4` odcinki `tunnel=yes` (bez tagu `layer`)** na szwie północnym `s8-zambrow-01 / 02`: `543211019` (`motorway`, S8, 68,28 m, w kaflu 12,727 m), `543211021` (`motorway`, S8, 68,0 m, w kaflu 60,385 m), `532055655` (`unclassified`, 75,303 m), `543211017` (`tertiary`, 76,2 m, w buforze północnym).
  - Ograniczenia HGV / dostęp: wszystkie odcinki S8 mają `maxaxleload=11.5`, `toll:hgv=yes`, `int_ref=E 67`, `maxspeed=120`, brak `hgv=no` / `maxweight` / `maxheight` / `maxlength`. Dopuszczalność i naciski pozostają `UNVERIFIED` do odbioru w terenie/oznakowaniu. `4` drogi `service` mają `access=no` (`957612906` `emergency_access`, `1155388181`, `1155388182`, `1155388183`).
  - Relacje `type=restriction`: `2` w `turn_restrictions.json` (`12093907`: `no_left_turn` `362620647→362620648` przez węzeł `3668924768`; `12093908`: `no_left_turn` `362620651→362620654` przez węzeł `4300294995`). W KRTG obie `unmapped` (`via-node: 0, via-way: 0, unmapped: 2`). Nie blokują przejazdu główną trasą S8.
  - Punkty `highway`: `motorway_junction` ×1, `crossing` ×1.

## Szwy planu i trasa dwukierunkowa
- `s8-zambrow-01 → s8-zambrow-02` (N, `y=591103`): plan `(747264.205003, 591103.000000)` vs graf `Bw543211019:5251319085-5251319086:0s` `(747264.205, 591103.000)`, `z=133,33 m`, Δ=`0,0000 m`.
- `s8-zambrow-02 → s8-zambrow-01` (N, `y=591103`): plan `(747315.577926, 591103.000000)` vs graf `Bw543211021:5186951476-5251319087:0e` `(747315.578, 591103.000)`, `z=133,23 m`, Δ=`0,0001 m`.
- `s8-zambrow-02 → s8-zambrow-03` (W, `x=746251`): plan `(746251.000000, 590784.706036)` vs graf `Bw561329744:3668924126-2709164007:0e` `(746251.000, 590784.706)`, `z=121,62 m`, Δ=`0,0000 m`.
- `s8-zambrow-03 → s8-zambrow-02` (W, `x=746251`): plan `(746251.000000, 590765.472925)` vs graf `Bw561329749:2709163889-3668924730:0s` `(746251.000, 590765.473)`, `z=121,56 m`, Δ=`0,0001 m`.
- **Osiągalność skierowana (`oneway` respektowane):**
  - Forward (`01→02` do `02→03`): `reachable=True`, `1063,335 m`, `7` krawędzi.
  - Reverse (`03→02` do `02→01`): `reachable=True`, `1118,279 m`, `6` krawędzi.
- `build_world --check-route`: `s8-zambrow-02: trasa OK (8 węzłów)`.
- `export-route.py`: `532` pkt, `1063,27 m` (`1063 m`), `step_m=2,0`, `maxspeed_kmh=[120]`.

## Wyniki `build_world`, QA i testy
- `build_region.py --region s8-zambrow-02 --offline-index`: exit 0 (`64 s`), `35` węzłów, `32` krawędzie (`7697,16 m`), `112` budynków.
- `build_world.py --region s8-zambrow-02 --context --refresh-restrictions`: exit 0 (`452,6 s`; cały blok z `--check-route` i `export-route.py`: `510,4 s`; slot `heavy` 4/5 zajęty i zwolniony w `finally`).
- Chunki: `64` GLB High (`341,20 MiB`) / `64` GLB Low (`88,97 MiB`), `51 438` instancji.
- `far_field`: `far_field.glb` `2,93 MiB` (`44 520` tris), `far_field.low.glb` `0,29 MiB` (`5 398` tris); `1102` budynków (`office`: 634, `hall`: 417, `house`: 48, `block`: 3), `364` poligony leśne, `118` linii energetycznych, `31` słupów (`power_lod` High: 13 słupów / 12 przęseł; Low: 3 / 2), `boundary_exclusions`: `bdot_source: 103`, `osm_source: 2`.
- `tunnels (ADR 0211)`: `tunnel0` (`2811 m²`, `clearance_m=4,7`, `cover_m=[-6.3, -0.56]`, `thin_cover_nodes=652`, `wall_gaps`: `c:w415548600` L `[124.0, 184.0]`), `tunnel1` (`203 m²`, `clearance_m=4,7`, `cover_m=[-5.7, -0.4]`, `thin_cover_nodes=38`, `wall_gaps=[]`).
- `terrain_walls_qa.json`: `2` ściany > `0,15 m` (`max_m=0,884`, obie na `c:w543211018:5251319086-10744841055:L:0` przy wyjściu z `tunnel1`, `n=1023,3–1023,7`); `verge_strips`: `max_m=0,983`, `skirt=3`, `steep_grass=24`.
- `roads_qa.json`: `24` łańcuchy, `8` skrzyżowań (`5` naprawionych), `axis_smoothing_deviation_m`: `p50=0,0`, `p95=1,625`, `max=4,25`. **`grade_over_limit`**: `2` odcinki S8 przy przejściu na szwie N: `c:w543211018:5251319086-10744841055` (`max_grade=0,0714 > 0,06`, `rms=1,718 m`) i `c:w543211021:5186951476-5251319087` (`max_grade=0,0813 > 0,06`, `rms=1,454 m`).
- `road_consistency_qa.json`: `10` przypadków (`marking_off_carriageway: 8`, `obstacle_in_lane: 2`), `0` na trasie (`on_route: {}`). Szczegół: `6`× `P-7b` na `verge_grass` przy zjazdach serwisowych (`w543211018`, `w561329756`), `2`× `P-7b` (`surface=none`) i `2`× `obstacle_in_lane` (`lane=0`, `s=4,5–8,5 m`) na jezdni powrotnej `w543211021` przy portalu `tunnel0`.
- `road_clearance`: `44 348` sprawdzonych, `47` przesuniętych, `1` obniżony, `25` przesuniętych+obniżonych, `8` usuniętych, `violations_after: 0`.
- `verge_flora (ADR 0324)`: `9482` tris (`24` sekcje, `52` odcinki rowów); `field_crops (ADR 0334 r3)`: `12 330` tris (`34` pasy kukurydzy, `5730` roślin miedz, `8` chunków z kartami / `26` odrzuconych).
- `KRTG v2`: `4713 B` (`4,6 KB`), `35` węzłów / `32` krawędzie (`oneway: 17`), `20` SCC (główna `11/13`, off-reach `18/13`).
- `overrides_applied: []`, `overrides_stale: []`.
- Estymacja budżetu klatki (`streetscape_qa.json`, `mesh_budget.frame_estimate`):
  - `route_s0133`: High `749 000` / Low `254 967` tris (`66` mat.)
  - `route_s0399`: High `945 343` / Low `235 735` tris (`57` mat.)
  - `route_s0665`: High `1 170 141` / Low `225 939` tris (`32` mat.)
  - `route_s0930`: High `596 215` / Low `114 657` tris (`20` mat.)
  - `edge-west`: High `687 086` / Low `123 195` tris (`43` mat.)
  - `edge-east`: High `175 505` / Low `40 038` tris (`16` mat.)
  - `edge-south`: High `272 848` / Low `69 380` tris (`1` mat.)
  - `edge-north`: High `411 338` / Low `147 674` tris (`47` mat.)
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **75 passed, 2 skipped** w `114,92 s` (rc=0).

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. **Szew północny `s8-zambrow-01 / 02` (`tunnel=yes` bez `layer`):** `tunnel0` ma lukę ściany (`w415548600` L `124–184 m`), ujemne `cover_m` (`[-6,3, -0,56]` / `[-5,7, -0,4]`), `2` ściany terenu `0,884 m`, `2` odcinki S8 ponad limit spadku (`max_grade` `0,0714` i `0,0813 > 0,06`) oraz `2` `obstacle_in_lane` na jezdni powrotnej `w543211021` (`s=4,5–8,5 m`). Wymaga inspekcji na PNG po imporcie obu sąsiadujących kafli (`s8-zambrow-01` + `02`) i ewentualnego `authored_override` / korekty profilu tunelu.
3. `6`× `marking_off_carriageway` (`P-7b` na `verge_grass`) przy zjazdach serwisowych (`w543211018`, `w561329756`).
4. `turn_restrictions` (`12093907`, `12093908`) są `unmapped` w KRTG (dotyczą łącznic zachodnich) — do weryfikacji po spięciu z `s8-zambrow-03`.
5. `maxaxleload=11.5` na S8 oraz brak `hgv`/`maxweight`/`maxheight` — dopuszczalność HGV pozostaje `UNVERIFIED`.
6. Integracja `Data/Streaming/route_links.yaml` z `s8-zambrow-01` i `s8-zambrow-03` po zbudowaniu sąsiadów.
