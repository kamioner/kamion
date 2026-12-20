# ADR 1045 — region `s19-krynice-01`: S19 — na północ od Fast (etap 7)

Status: Proposed (agent `tile-s19-krynice-01-s25`, gałąź `tile-s19-krynice-01-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0357, ADR 0960, plan `Data/Plans/d67-etap7/PLAN.md`.

## Kontekst
Kafel `s19-krynice-01` należy do korytarza etapu 0 / etapu 7 planu Podlasia (`d67-etap7`, łańcuch S19, zależność kolejki: `dk65-02`). Przez zachodnią część kafla przebiega główny korytarz S19;65 (`motorway` od południa przechodzący w `primary ref=65` wg stanu OSM `podlaskie-261108.osm.pbf`, otwarcie 20.10.2026 — ADR 0357). Cały graf drogowy liczy 120 węzłów i 117 krawędzi (19 099,59 m), a w obrębie kafla znajduje się 568 budynków.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(-4,2)`, `EPSG:2180` bbox `[768779, 599295, 770827, 601343]` (2048 × 2048 m), kotwica `(769803.0, 600319.0)`, wysokość kotwicy z NMT `origin.z = 126,01 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`cmd /c rmdir`, dane main nienaruszone; zweryfikowano pusty `LinkType`). Skopiowano 15/15 plików (563,66 MB) z `F:\kamion-archiwum\cache-prep\s19-krynice-01` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2002` i `2061`) ze sprawdzeniem rozmiaru i SHA-256 względem `Data/SourceManifests/` (`artifacts/tile-s19-krynice-01-s25/staging_sha256.json`: `ok=15, bad=0`). Brak `sources.authored.json`; `ingest.py` celowo potwierdził indeks offline (exit 1 zgodnie z planem) i wskazano `build_region.py --region s19-krynice-01 --offline-index` (ADR 0960, margines 32 m).
3. **Powiat:** `teryt_powiat: '2002'` (białostocki) dla rdzenia; powiat `2061` wykorzystywany do pierścienia `far_field` (±4200 m).
4. **Brak importu Win64 w tym kroku:** import Win64 oraz `visual-qa` High (`clear` + `overcast`) oczekują na uzgodnienie z liderem — odbiór playera oznaczony jako **oczekujący**. Wygenerowany plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s19-krynice-01_route.bytes` (11 059 B) nie jest commitowany (zgodnie z ADR 0166 i zakresem oddania).
5. **Flagi rejestru:** brak flag `rail`/`water` w rejestrze; audyt PBF (+50 m) potwierdza `0` linii kolejowych i `62` cieki (36 `drain`, 25 `ditch`, 1 bezimienny `stream` `1146053347`), brak `river`.

## Dane, styki NMT/ORTO i audyt OSM
- **NMT (`wave-offline-nmt-s19-krynice-01`, 2025-05-25, `PL-EVRF2007-NH`, 1,00 m):** 4 arkusze `N-34-107-A-c-1-3/1-4/3-1/3-2`. `2049×2049`, `missing_samples=0`, zakres `113,12–155,87 m` (śr. `129,115 m`, kotwica `126,01 m`).
- **Zgodność roczników i SHA na szwach NMT:**
  - `s19-krynice-01` ↔ `dk65-02` (S, `y=599295`): wspólne `N-34-107-A-c-3-1` (`34204fec22f7`) i `N-34-107-A-c-3-2` (`03eaec4ebb4d`) — identyczne SHA i data `2025-05-25`; zmierzona różnica wysokości NMT na szwie: `max_abs_diff=0,000519 m`, `p95=0,000427 m`, `mean=0,000188 m`.
  - `s19-krynice-01` ↔ `s19-krynice-02` (N, `y=601343`): wspólne `N-34-107-A-c-1-3` (`04a41872b658`), `N-34-107-A-c-1-4` (`d1f9633cc78b`) i `N-34-107-A-c-3-2` (`03eaec4ebb4d`) — identyczne SHA i data `2025-05-25`.
- **ORTO (`wave-offline-orto-s19-krynice-01`, RGB 0,25 m, 2024-05-27):** 4 arkusze `N-34-107-A-c-1-3` (`aaa3525d78f5`), `1-4` (`54f7b9db90f6`), `3-1` (`47f240ad5795`), `3-2` (`0810dec562de`) — spójny rocznik `2024-05-27` (identyczne SHA jak w `dk65-02` i `s19-krynice-02`), mozaika `8192×8192`, `missing_pixels=0 / 67 108 864`, `EPSG:2180`. Oba rastry pochodzą sprzed otwarcia S19 (20.10.2026) — ortofoto służy wyłącznie do QA i dopasowania geometrii.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń `[23.02493, 53.1898, 23.05725, 53.20921]` (`True`) i bufor ±4200 m `[22.95873, 53.14997, 23.12362, 53.24899]` (`True`).
- **Budynki:** 568 (`gugik_lod1_2024`: 382, `bdot10k_storeys`: 119, `default`: 61, `osm_levels`: 6; wys. `2,26–18,95 m`). W `world`: `house`: 248, `shed`: 245, `office`: 71, `hall`: 4, `docks`: 0. Dachy domów: `gable:lod1`: 94, `gable:lod1+multi`: 39, `gable:lod2`: 30, `gable:lod2+multi`: 41, `gable:lod2_ridge`: 2, `gable:lod2_ridge+multi`: 2, `hip:lod1`: 15, `hip:lod2`: 25.
- **Mosty, kolej, woda, budowy, ograniczenia HGV (`podlaskie-261108.osm.pbf`, bufor +50 m):**
  - `3` mosty/wiadukty w grafie jezdnym: `w1457994927` (`primary ref=65`, `bridge=yes`, `15,69 m`), `w1457994925` (`primary ref=65`, `bridge=yes`, `15,96 m`), `w1457994930` (`tertiary`, `bridge=viaduct`, `46,04 m`). W `roads_qa.json`: `span_m` 15,5 / 15,5 / 46,0 m (`confidence: low`, `piers: 0` — wysokość pomostu interpolowana między przyczółkami). W surowym PBF dodatkowo 5 obiektów poza grafem jezdnym (`track`: `810762513`, `810762517`; `path`: `1385305940`, `1516160132`; `construction`: `1551929506`).
  - `0` linii kolejowych; `62` cieki (`drain`: 36, `ditch`: 25, `stream`: 1 bezimienny `1146053347`).
  - `20` odcinków `construction`/`proposed` (18 `construction`, 2 `proposed`; w tym `S19` jako `highway=construction` poza czynnym przebiegiem oraz `unclassified`/`service`) — brak w grafie jezdnym.
  - `0` relacji `type=restriction` (potwierdzone przez `--refresh-restrictions`).
  - `maxaxleload=11.5` na wszystkich czynnych odcinkach S19/DK65 (`1151531590`, `1151531591`, `1151531592`, `1151531593`, `1151531594`, `1151531597`, `1457994925`, `1457994926`, `1457994927`, `1457994931`, `1457994932`, `1570446117`, `1570446118`); `0` tagów `hgv`, `maxweight`, `maxheight`; na węźle `10279810824` `motor_vehicle=no`, na bocznych drogach `service`/`track` pojedyncze `access=no`/`private`/`destination`. Brak zakazów w OSM nie oznacza ich braku w terenie — dopuszczalność HGV i skrajnie obiektów pozostają `UNVERIFIED`.

## Szwy planu i trasa dwukierunkowa
- `tam`, `dk65-02 → s19-krynice-01` (S): plan `(769159.060002, 599295.000000)` vs graf `Bw1457994931:4236127142-10712325701:0s` `(769159.060, 599295.000)`, `z_nmt=118,78 m`, Δ=`0,0000 m`, `lanes=2`, `maxspeed=120`.
- `tam`, `s19-krynice-01 → s19-krynice-02` (N): plan `(769515.027354, 601343.000000)` vs graf `Bw1457994926:13371361419-10712325680:0e` `(769515.027, 601343.000)`, `z_nmt=131,73 m`, Δ=`0,0004 m`, `lanes=3`, `maxspeed=100`.
- `powrot`, `s19-krynice-02 → s19-krynice-01` (N): plan `(769500.584902, 601343.000000)` vs graf `Bw1151531597:10711806890-13371361418:0s` `(769500.585, 601343.000)`, `z_nmt=131,65 m`, Δ=`0,0001 m`, `lanes=3`, `maxspeed=100`.
- `powrot`, `s19-krynice-01 → dk65-02` (S): plan `(769144.597006, 599295.000000)` vs graf `Bw1457994932:10712325700-4236127141:0e` `(769144.597, 599295.000)`, `z_nmt=118,87 m`, Δ=`0,0000 m`, `lanes=2`, `maxspeed=120`.
- Szew południowy z `dk65-02` (`y=599295`): 9/9 krawędzi zgodnych co do `osm_way`/geometrii (`dx=0,0000 m`).
- Routing jednokierunkowy S19: `tam` 2084,298 m (7 krawędzi: `1457994931 → 1151531590 → 1570446117 → 1151531594 → 1151531593 → 1457994927 → 1457994926`), `powrot` 2084,270 m (6 krawędzi: `1151531597 → 1457994925 → 1151531592 → 1570446118 → 1151531591 → 1457994932`). Przejazdy pod prąd zablokowane.
- `build_world --check-route`: `s19-krynice-01: trasa OK (8 węzłów)`. `export-route.py`: `1043` pkt (`step_m=2.0`), `2084,84 m` (`maxspeed=[100.0, 120.0]`).

## Wyniki `build_world`, QA i testy
- `build_world.py --region s19-krynice-01 --context --refresh-restrictions`: exit 0, `913,4 s` (slot `heavy` zajęty i zwolniony w `finally`).
- Chunki: `64` GLB (`514,90 MiB` High / `236,83 MiB` Low), `14 806` instancji; dodatkowo `far_field.glb` (`3,44 MiB`) i `far_field.low.glb` (`0,29 MiB`).
- `far_field`: High `50 435` tris, Low `5 431` tris (`2056` budynków: `office: 1396, house: 331, hall: 282, block: 47`; `563` poligony leśne; `149` linii, `9` WN BDOT, `21` SN w pobliżu, `10` masztów, `109` słupów SN, `3` kominy).
- `terrain_walls_qa.json`: `0` ścian > 0,15 m (`max_m: 0.0`).
- `road_consistency_qa.json`: `7` przypadków (`lane_blind_end` na bocznych skrzyżowaniach `j:n10712325688`, `j:n10279810825`, `j:n10855559126`), **`0` na trasie** (`on_route: {}`).
- `road clearance`: `11 184` sprawdzonych, `72` przesuniętych, `2` obniżone, `41` przesunięte+obniżone, `13` usuniętych, `removed_final: 0`, `violations_after: 0`.
- `roads_qa.json`: `90` łańcuchów, `40` skrzyżowań, `grade_over_limit: []`, `axis_smoothing_deviation_m` max `1,195 m` (p50 `0,0`, p95 `0,04`).
- `KRTG v2`: `10,8 KB` (`11 059 B`), `120` węzłów / `117` krawędzi (`oneway 13`, `limit-tagged 13`, `lane blocks 13`), `19` SCC (główna `95/97`, poza zasięgiem `25/20`).
- `field crops` (ADR 0334 r3): `37 646` tris (`maize`: 39 pasów; `baulk_sward`: 12 007 roślin; brak klucza `water` w `world_manifest.json`).
- Budżet klatki (estymacja generatora `streetscape_qa.json`, `mesh_budget.frame_estimate`):
  - `route_s0149`: High `986 261` / Low `375 502` tris (73 mat.)
  - `route_s0447`: High `1 241 578` / Low `449 644` tris (67 mat.)
  - `route_s0744`: High `1 160 781` / Low `395 848` tris (61 mat.)
  - `route_s1042`: High `746 773` / Low `257 409` tris (55 mat.)
  - `route_s1340`: High `738 668` / Low `248 305` tris (54 mat.)
  - `route_s1638`: High `589 545` / Low `178 508` tris (46 mat.)
  - `route_s1935`: High `415 454` / Low `92 892` tris (36 mat.)
  - `edge-west`: High `327 158` / Low `98 914` tris (50 mat.)
  - `edge-east`: High `189 061` / Low `62 507` tris (40 mat.)
  - `edge-south`: High `157 225` / Low `54 251` tris (15 mat.)
  - `edge-north`: High `299 075` / Low `88 629` tris (36 mat.)
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **75 passed, 2 skipped** w `181,56 s` (`0:03:01`).

## Otwarte do odbioru i szlifu
1. Import Win64 i `visual-qa` High (`clear` + `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. Weryfikacja w grze 3 mostów/wiaduktów (`w1457994927`, `w1457994925`, `w1457994930`, `confidence: low`, `piers: 0`) oraz pasów pomocniczych na północnym szwie (`lanes=3` na wlotach `1457994926` i `1151531597`).
3. Weryfikacja skarp i barier na odcinkach nasypu (`embankment_check`: max spadek `5,38 m` na `c:w1151531590:10712325701-10712325482` i `5,27 m` na `c:w1151531591:4236127144-10712325700`).
4. 7 przypadków `lane_blind_end` na bocznych skrzyżowaniach (`on_route: false`, `0` na trasie).
5. Przejazd zestawem po imporcie oraz potwierdzenie realnego oznakowania, zakazów HGV i stanu odcinków `construction` (NMT z `2025-05-25` i ORTO z `2024-05-27` sprzed otwarcia S19 w `2026-10-20`).
6. Różnica `120 → 100 km/h` na przejściu `motorway S19;65` → `primary ref=65` (way `1151531594`/`1151531592`) — sprawdzić czy zmiana klasy i oznakowanie `B-33` zgadzają się z rzeczywistym stanem po otwarciu.
