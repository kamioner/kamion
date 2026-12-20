# ADR 1042 — region `dw676-suprasl-05`: DW676 (Wygoda → Supraśl, odcinek 5)

Status: Proposed (agent `tile-dw676-suprasl-05-s25`, gałąź `tile-dw676-suprasl-05-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, plan `Data/Plans/d67-etap4/PLAN.md`.

## Kontekst
Kafel `dw676-suprasl-05` należy do etapu 4 planu Podlasia (`d67-etap4`, łańcuch DW676, zależność kolejki: `dw676-suprasl-04`). Przez kafel przebiega `2551,755 m` drogi wojewódzkiej DW676 (`highway=secondary`, `ref=676`, `surface=asphalt`, `oneway=no`, 11 krawędzi grafu), w tym wiadukt nad doliną/ciekiem Pilnica `osm_way=542977574` (`621,228 m`, `bridge=viaduct`, `layer=2`, `lanes=2`, `maxspeed=90`). Pozostałą sieć tworzą drogi `residential` (`4026,0 m`), `service` (`634,2 m`) i `unclassified` (`67,3 m`); łącznie `58` węzłów grafu, `55` krawędzi, `165` budynków.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(4,2)`, `EPSG:2180` bbox `[785163, 599295, 787211, 601343]` (2048 × 2048 m), kotwica `(786187, 600319)`, wysokość kotwicy z NMT `origin.z = 157,96 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`cmd /c rmdir`, dane main nienaruszone). Skopiowano `15/15` plików (`566,73 MB`) z `F:\kamion-archiwum\cache-prep\dw676-suprasl-05` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2002` i `2061`) ze sprawdzeniem rozmiaru i SHA-256 względem `Data/SourceManifests/` (`artifacts/tile-dw676-suprasl-05-s25/staging_sha256.json`: `ok=15, bad=0, unchecked=[]`). Brak `sources.authored.json`; `ingest.py` celowo wskazuje `build_region.py --region dw676-suprasl-05 --offline-index` (ADR 0960, margines 32 m).
3. **Powiat:** rdzeń w 100 % w powiecie `2002` (białostocki); powiat `2061` używany wyłącznie w otoczeniu `far_field` (±4200 m).
4. **Brak importu Win64 w tym kroku:** import Win64 oraz visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem. Wygenerowany plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/dw676-suprasl-05_route.bytes` (`5007 B`) nie jest commitowany (zgodnie z ADR 0166 i zakresem oddania).
5. **Woda i wiadukt (do decyzji lidera):** `regions.py` ma `water=False` i `rail=False`. Audyt PBF (bufor +50 m) wykazał ciek **Pilnica** (`waterway=stream` ×7, 3 przepusty `tunnel=culvert`), 2 odcinki `canal`, 1 `drain` i 112 `ditch`. Wiadukt `542977574` (`621,228 m`) nie jest jeszcze podłączony jako `hero bridge` (`hero bridges: applied=[], stale=[]`).

## Dane, styki NMT/ORTO i audyt OSM
- **NMT (`wave-offline-nmt-dw676-suprasl-05`, 2025-05-21, `PL-EVRF2007-NH`):** 4 arkusze `N-34-107-B-c-3-1/2/3/4`. `2049×2049`, `missing_samples=0`, zakres `121,59–163,15 m` (śr. `136,032 m`).
- **Zgodność roczników i SHA na szwach NMT i ORTO:**
  - `dw676-suprasl-04 ↔ 05` (W, `x=785163`): wspólne NMT `N-34-107-B-c-3-1` (`befbcfde6d8d`), `N-34-107-B-c-3-3` (`846dc0413807`), oba `2025-05-21`; wspólne ORTO `3-1` (`31c7adaad2b2`), `3-3` (`e1f3fecc81e8`), oba `2024-05-26`. Identyczne SHA.
  - `dw676-suprasl-05 ↔ 06` (E, `x=787211`): wspólne NMT `N-34-107-B-c-3-2` (`db0f7f55af2a`), `N-34-107-B-c-3-4` (`729f3888d5c9`), oba `2025-05-21`; wspólne ORTO `3-2` (`05f0ca053bb7`), `3-4` (`7c3735aadf52`), oba `2024-05-26`. Identyczne SHA.
- **ORTO (`wave-offline-orto-dw676-suprasl-05`, RGB 0,25 m, 2024-05-26):** mozaika `8192×8192`, `missing_pixels=0 / 67 108 864`, `EPSG:2180`.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń `[23.26955, 53.18121, 23.30196, 53.20067]` i bufor ±4200 m `[23.20317, 53.14127, 23.36851, 53.24057]`.
- **Budynki:** `165` (`gugik_lod1_2024`: 130, `bdot10k_storeys`: 26, `default`: 7, `osm_levels`: 2; wys. `2,36–12,59 m`). W `world`: `house`: 95, `shed`: 48, `office`: 13, `hall`: 9, `docks`: 0. Dachy domów: `gable:lod2`: 25, `gable:lod2+multi`: 22, `hip:lod2`: 18, `gable:lod1`: 17, `gable:lod1+multi`: 7, `hip:lod1`: 4, `gable:lod2_ridge`: 2. Weathering: `new`: 41, `old`: 10, `prl`: 45.
- **Mosty, kolej, woda, budowy, ograniczenia HGV (`podlaskie-261108.osm.pbf`, bufor +50 m):**
  - `5` mostów/wiaduktów w PBF: `542977574` (DW676 `viaduct`, `layer=2`, `621,228 m`), `815051542` (`cycleway` `viaduct`, `layer=2`), `307305332` (`residential`, `bridge=yes`, `layer=1`, `13,154 m`), `761781646` (`track`), `761959804` (`path`). W grafie dróg: `542977574` i `307305332`.
  - `0` linii kolejowych, `0` budów (`construction`/`proposed`).
  - Cieki: `stream`: 7 (Pilnica), `ditch`: 112, `canal`: 2, `drain`: 1; `3` przepusty (`tunnel=culvert`).
  - `2` relacje `type=restriction` (potwierdzone przez `--refresh-restrictions`): `8908656` (`only_straight_on`, `hgv_only=false`, `642937710→967982548` via `n322526588`) oraz `8908657` (`only_straight_on`, `hgv_only=false`, `642938021→603762856` via `n6051597201`).
  - Ograniczenia HGV w buforze: brak `hgv=no`, `maxweight`, `maxheight`, `maxaxleload` na drogach i węzłach (`access=yes` na `n2058774636`, `barrier=gate` + `access=destination` na `n7533628253`, `access=permissive` na 3 drogach `track`/`path`). Węzeł z `hgv.csv` planu (`3039326453`, `hgv=no`, `PL:sign_B-5`, `maxgvweightrating:hgv=3.5`) leży w `(781074.73, 597357.91)` — poza tym kaflem (rejon `dw676-suprasl-02`). Brak tagów nie oznacza braku zakazów — dopuszczalność HGV pozostaje `UNVERIFIED`.
  - Słupki kilometrowe (`highway=milestone`, `ref=676`): km 15 (`4646706528`, interpolacja), km 16 (`2349145064`, GPS), km 17 (`2349145065`, GPS). Miejscowości: `Krasne` (`isolated_dwelling`), `Komosa` (`locality`).

## Szwy planu i trasa dwukierunkowa
- `dw676-suprasl-04 → dw676-suprasl-05` (W, `x=785163`): plan `(785163.000, 600123.675931)` vs graf `Bw672186795:6294604018-6294604019:0s` `(785163.000, 600123.659)`, `z_terrain=131,59 m`, Δ=`0,0169 m`.
- `dw676-suprasl-05 → dw676-suprasl-06` (E, `x=787211`): plan `(787211.000, 601318.196787)` vs graf `Bw642937709:5656028650-412171905:0e` `(787211.000, 601318.187)`, `z_terrain=145,34 m`, Δ=`0,0098 m`.
- Przejazd DW676 (11 krawędzi, wszystkie `oneway=no`) osiągalny w obu kierunkach (`04→06` i `06→04`, po `2551,755 m`).
- `build_world --check-route`: `dw676-suprasl-05: trasa OK (14 węzłów)`.
- **UWAGA (`route_start.json`):** wyeksportowana trasa ma `1419` pkt i `2837,43 m`, ponieważ zawiera nawrót `n8955319500 → n322526588 → n8955319500 → n322526588` (ok. `+285 m` względem `2551,755 m`). `route_endpoints.json` nie był zmieniany (pochodzi z upstreamu); do sprawdzenia przed odbiorem playera.

## Wyniki `build_world`, QA i testy
- `build_world.py --region dw676-suprasl-05 --context --refresh-restrictions`: exit 0, `557,1 s` (cały przebieg z `--check-route` i `export-route.py`: `627,5 s`; slot `heavy` zajęty i zwolniony w `finally`).
- Chunki: `64` GLB High (`357,55 MiB`) + `64` Low (`98,35 MiB`), `251 412` instancji.
- `far_field`: High `76 481` tris (`4,81 MB`), Low `9 043` tris (`0,47 MB`); `1586` budynków (`office`: 1044, `house`: 394, `hall`: 100, `block`: 48), `627` poligonów leśnych, `84` linie (`0` WN, `18` SN w pobliżu, `70` słupów SN, `1` maszt).
- `terrain_walls_qa.json`: `0` ścian > 0,15 m (`max_m: 0.0`).
- `road clearance`: `227 598` sprawdzonych, `130` przesuniętych, `2` obniżone, `54` przesunięte+obniżone, `17` usuniętych, `removed_final: 0`, `violations_after: 0`.
- `roads_qa.json`: `43` łańcuchy, `grade_over_limit: []`, `axis_smoothing_dev_max_m` (p50 `0,01`, p95 `0,42`, max `0,44`). Łańcuch wiaduktu `c:w542977574:5656028641-5656028634`: `bridge_m=620,6`, `length_m=1122,8`, `max_grade=0,0952` (≤ limit `0,11`), `width_m=[7.0]`.
- **`road_consistency_qa.json`: `97` przypadków** (`on_route: {}` z powodu `route_segments_s_m: null` — faktycznie **95 z 97 leży na DW676!**):
  - `68` `obstacle_in_lane` (`52` `verge_grass`, `16` `kerb`) — **100 % na środku wiaduktu `c:w542977574:5656028641-5656028634`** (`s=449,8–575,8 m`, `e=717,0–797,49`, `n=392,08–488,42`).
  - `26` `marking_off_carriageway` (`centre`, powierzchnie `verge_grass` / `yard`) — **100 % na tym samym odcinku wiaduktu `542977574`** (`e=716,27–795,63`).
  - `1` `arrow_no_exit` (`right`) na `c:w1307782370:13261968720-322526586` przy `j:n322526588` (DW676).
  - `2` `lane_blind_end` (`kerb`) poza DW676 (`w345708629`, `w937422428` przy `j:n1917447430`).
- `KRTG v2`: `4,9 KB` (`5007 B`), `58` węzłów / `55` krawędzi (`oneway=3`), 2 relacje via-node (`0` unmapped), 6 SCC (główna `24/25`, poza zasięgiem `34/30`).
- `verge flora` (ADR 0324): `10 150` tris (`6` sekcji); `field crops` (ADR 0334 r3): `35` roślin `baulk_sward`, `9` chunków z kartami, `0` tris łanów głównych.
- Budżet klatki (estymacja generatora `streetscape_qa.json`, `mesh_budget.frame_estimate`, vs `docs/06` §6):
  - `route_s0176`: High `1 983 880` / Low `496 727` tris (56 mat.)
  - `route_s0529`: High `1 938 142` / Low `463 200` tris (57 mat.)
  - `route_s0882`: High `1 941 240` / Low `461 206` tris (55 mat.)
  - `route_s1234`: High **`2 130 547`** / Low `453 109` tris (55 mat.) — nieznacznie ponad hipotezą `1,5–2 mln` (`trees_lod1`)
  - `route_s1587`: High `1 850 217` / Low `409 689` tris (53 mat.)
  - `route_s1939`: High `1 387 044` / Low `274 724` tris (52 mat.)
  - `route_s2292`: High `962 724` / Low `206 265` tris (49 mat.)
  - `route_s2645`: High `1 160 475` / Low `147 587` tris (17 mat.)
  - `edge-west`: High `876 284` / Low `178 350` tris (22 mat.); `edge-east`: High `914 650` / Low `150 558` tris (17 mat.)
  - `edge-south`: High `476 684` / Low `122 478` tris (46 mat.); `edge-north`: High `273 360` / Low `69 592` tris (1 mat.)
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **`75 passed, 2 skipped` w `76,70 s`**.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. **Pilnica viaduct `542977574` (`621 m`):** zdiagnozować i naprawić `68` `obstacle_in_lane` + `26` `marking_off_carriageway` na środku pomostu (`s=449,8–575,8 m`) oraz rozważyć podłączenie `hero bridge` (podpory, balustrady, widoczność nad ciekiem Pilnica).
3. **Nawrót w `route_start.json`:** `n8955319500 → n322526588 → n8955319500 → n322526588` (`2837,43 m` zamiast `2551,755 m`) — sprawdzić `via_epsg2180[1]` i snapping w `export-route.py`.
4. Decyzja lidera ws. flagi `water=True` dla cieku Pilnica (`waterway=stream` ×7) w `tools/worldgen/regions.py`.
5. `arrow_no_exit` ×1 przy `j:n322526588` (DW676) i `lane_blind_end` ×2 poza DW676 (`j:n1917447430`).
6. Pomiar `route_s1234` High (`2,13 mln` tris estymowanych) na docelowym PC po imporcie Win64.
7. Odbiór wspólnego narożnika `05–06–07` (`E 787211, N 601343`) w kadrze z kabiny i z góry po wygenerowaniu sąsiadów.
