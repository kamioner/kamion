# ADR 1043 — region `dw676-suprasl-06`: DW676 (Wygoda → Supraśl, odcinek 6)

Status: Proposed (agent `tile-dw676-suprasl-06-s25`, gałąź `tile-dw676-suprasl-06-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0231, ADR 0960, plan `Data/Plans/d67-etap4/PLAN.md`.

## Kontekst
Kafel `dw676-suprasl-06` należy do etapu 4 planu Podlasia (`d67-etap4`, łańcuch DW676, zależność kolejki: `dw676-suprasl-05`). Jest to **kafel narożny** (`no_standalone_start: true`, ADR 0231 — tylko streaming z załadowanymi sąsiadami `05` i `07`): droga wojewódzka DW676 (`osm_way=642937709`, `highway=secondary`, `ref=676`, `surface=asphalt`, `oneway=no`, `lanes=2`, `maxspeed=90`, szer. BDOT10k `6,0 m` / jezdnia w `roads_qa` `7,0 m` wg PTB2022 §17) ścina wyłącznie narożnik NW na długości `27,28 m`. W rdzeniu znajdują się wyłącznie tereny leśne (`0` budynków, `288 483` drzew), `2` węzły i `1` krawędź grafu dróg oraz fragment asfaltowej drogi rowerowej (`osm_way=642937712`, `40,5 m`, `ddr`).

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(5,2)`, `EPSG:2180` bbox `[787211, 599295, 789259, 601343]` (2048 × 2048 m), kotwica `(788235, 600319)`, wysokość kotwicy z NMT `origin.z = 148,57 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`cmd /c rmdir`, dane `main` nienaruszone). Skopiowano `12/12` plików (`528,04 MB`) z `F:\kamion-archiwum\cache-prep\dw676-suprasl-06` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatu `2002`) ze sprawdzeniem rozmiaru i SHA-256 względem `Data/SourceManifests/` (`artifacts/tile-dw676-suprasl-06-s25/staging_sha256.json`: `ok=12, bad=0, unchecked=[]`). Brak `sources.authored.json`; `ingest.py` celowo kieruje do `build_region.py --region dw676-suprasl-06 --offline-index` (ADR 0960, margines 32 m).
3. **Powiat:** `2002` (białostocki) — pełne pokrycie rdzenia i `far_field` bez potrzeby paczek powiatu `2061` (`far_field` ukończony z `0` błędów).
4. **Brak importu Win64 w tym kroku:** import Win64 oraz visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem. Wygenerowany plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/dw676-suprasl-06_route.bytes` (`86 B`) nie jest commitowany (zgodnie z ADR 0166 i zakresem oddania).
5. **Woda (do decyzji lidera):** `regions.py` ma `water=False` i `rail=False`. Audyt PBF (bufor +50 m) wykazał ciek **Pilnica** (`way 1444552810`, `853,13 m` w rdzeniu) i bezimienny dopływ (`way 1444595092`, `835,37 m` w rdzeniu), ponadto poza rdzeniem przepust `1444595091` (`8,35 m`, `tunnel=culvert`) i staw `1444595094` (`natural=water`, `water=pond`). W samym rdzeniu brak mostów.

## Dane, styki NMT/ORTO i audyt OSM
- **NMT (`wave-offline-nmt-dw676-suprasl-06`, 2025-05-21, `PL-EVRF2007-NH`):** 4 arkusze `N-34-107-B-c-3-2`, `3-4`, `4-1`, `4-3`. `2049×2049`, `missing_samples=0`, zakres `128,61–164,68 m` (śr. `146,166 m`).
- **ORTO (`wave-offline-orto-dw676-suprasl-06`, RGB 0,25 m, 2024-05-26):** mozaika `8192×8192`, `missing_pixels=0 / 67 108 864`, `EPSG:2180`.
- **Zgodność roczników i SHA na szwach NMT i ORTO:**
  - `dw676-suprasl-05 ↔ 06` (W, `x=787211`): wspólne NMT `N-34-107-B-c-3-2` (`db0f7f55af2a`), `N-34-107-B-c-3-4` (`729f3888d5c9`), oba `2025-05-21`; wspólne ORTO `3-2` (`05f0ca053bb7`), `3-4` (`7c3735aadf52`), oba `2024-05-26`. Identyczne SHA.
  - `dw676-suprasl-06 ↔ 07` (N, `y=601343`): wspólne NMT `N-34-107-B-c-3-2` (`db0f7f55af2a`), `N-34-107-B-c-4-1` (`0329ead1d566`), oba `2025-05-21`; wspólne ORTO `3-2` (`05f0ca053bb7`), `4-1` (`958da03a1c58`), oba `2024-05-26`. Identyczne SHA.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń `[23.30012, 53.18121, 23.33254, 53.19846]` i bufor ±4200 m `[23.23372, 53.14579, 23.39912, 53.23381]`.
- **Budynki:** `0` w rdzeniu (`buildings.geojson: features=[]`). W `far_field`: `1212` (`office`: 874, `house`: 221, `hall`: 82, `block`: 35; wys. `gugik-lod1-measuredHeight`: 643, `WORKING_VALUE-osm-storeys-typology`: 533, `WORKING_VALUE-bdot-storeys-typology`: 36).
- **Mosty, kolej, woda, budowy, ograniczenia HGV (`podlaskie-261108.osm.pbf`, bufor +50 m):**
  - `0` mostów/wiaduktów, `0` linii kolejowych, `0` budów (`construction`/`proposed`), `0` słupków kilometrowych, `0` miejscowości (`place`).
  - `0` relacji `type=restriction` (potwierdzone przez `--refresh-restrictions`).
  - Cieki: `stream`: 3 (`Pilnica` ×2 w tym 1 przepust poza rdzeniem, bezimienny ×1), `water_areas`: 1 (staw poza rdzeniem).
  - Ograniczenia HGV w buforze: brak `hgv=no`, `maxweight`, `maxheight`, `maxaxleload` na drogach kołowych i węzłach (`hgv_nodes=0`). Jedyny wpis z tagami dostępu to ścieżka leśna `way 1521038798` (`highway=path`, `access=permissive`, `motor_vehicle=no`, `surface=unpaved`). Węzeł z `hgv.csv` planu (`3039326453`, `hgv=no`, `PL:sign_B-5`, `maxgvweightrating:hgv=3.5`) leży w `(781074.73, 597357.91)` — poza tym kaflem (rejon `dw676-suprasl-02`). Brak tagów nie oznacza braku zakazów — dopuszczalność HGV pozostaje `UNVERIFIED`.
  - Drogi w rdzeniu (węzły ściśle wewnątrz bbox): `track`: 30, `path`: 5, `cycleway`: 1. W buforze +50 m (z przecięciami): `track`: 31, `path`: 6, `residential`: 2, `secondary`: 2, `cycleway`: 1.

## Szwy planu i trasa dwukierunkowa
- `dw676-suprasl-05 → dw676-suprasl-06` (W, `x=787211`): plan `(787211.000, 601318.196787)` vs graf `Bw642937709:5656028650-412171905:0s` `(787211.000, 601318.187)`, `z_terrain=145,34 m`, Δ vs plan = `0,0098 m`, Δ vs `dw676-suprasl-05` = **`0,0 m`**, Δz vs `dw676-suprasl-05` = **`0,0 m`**.
- `dw676-suprasl-06 → dw676-suprasl-07` (N, `y=601343`): plan `(787222.332110, 601343.000)` vs graf `Bw642937709:5656028650-412171905:0e` `(787222.337, 601343.000)`, `z_terrain=146,11 m`, Δ vs plan = `0,0049 m`.
- Przejazd DW676 (`1` krawędź, `oneway=no`, `27,28 m`) osiągalny w obu kierunkach (`05→07` i `07→05`).
- `build_world --check-route`: `dw676-suprasl-06: trasa OK (2 węzłów)`.
- `export-route.py`: `route_start.json` ma `14` pkt, `27,28 m` (czysta linia bez nawrotów).

## Wyniki `build_world`, QA i testy
- `build_world.py --region dw676-suprasl-06 --context --refresh-restrictions`: exit 0, `344,68 s` (slot `heavy` zajęty i zwolniony w `finally`; drobny błąd składni zwracanej wartości w lokalnym skrypcie PowerShell nie wpłynął na sukces `build_world`).
- `--check-route` i `export-route.py`: exit 0 (`12 s`, slot `heavy` zajęty i zwolniony).
- Chunki: `64` GLB High (`296,83 MiB`) + `64` Low (`50,55 MiB`), `288 795` instancji (łącznie katalog `world`: `198` plików, `417,03 MB`).
- Drzewa: `288 483` (`pine`: 83 597, `birch`: 48 661, `spruce`: 43 544, `shrub`: 38 113, `maple`: 21 739, `alder`: 19 271, `linden`: 15 702, `birchyoung`: 15 142, `pineyoung`: 2 716, `floor`: 310); `forest hlod`: `1014` komórek, `166 331` tris.
- `far_field`: High `87 929` tris (`5 326 848 B`), Low `10 507` tris (`544 544 B`); `1212` budynków, `529` poligonów leśnych, `57` linii (`0` WN, `4` SN w pobliżu, `37` słupów SN, `34` przęsła, `2` maszty).
- `terrain_walls_qa.json`: `21` `steep_grass:verge_grass` (`max_m: 0,40`, wszystkie wzdłuż prawej skarpy DW676 `c:w642937709:5656028650-412171905:R`, `e=-1023,9…-1023,2`, `n=1010,6…1014,1`).
- `road clearance`: `288 485` sprawdzonych, `0` przesuniętych, `0` obniżonych, `0` usuniętych, `violations_after: 0`.
- `roads_qa.json`: `1` łańcuch (`27,3 m`), `max_grade=0,0288` (limit `0,07`), `axis_smoothing_dev_max_m=0,0`, `grade_over_limit: []`, `overrides_applied: []`, `overrides_stale: []`, `profile_rms_vs_nmt_m=0,008`.
- `road_consistency_qa.json`: **`0` przypadków**.
- `KRTG v2`: `86 B`, `2` węzły / `1` krawędź (`oneway=0`), `0` relacji, `1` SCC (główna `2/1`, poza zasięgiem `0/0`).
- `verge flora` (ADR 0324): `10` tris (`1` sekcja, `5` kart); `field crops` (ADR 0334 r3): `0` tris.
- Budżet klatki (estymacja generatora `streetscape_qa.json`, `mesh_budget.frame_estimate`, vs `docs/06` §6):
  - `route_s0005`: High `546 776` / Low `101 996` tris (14 mat.)
  - `route_s0014`: High `525 172` / Low `98 022` tris (14 mat.)
  - `route_s0023`: High `502 116` / Low `90 140` tris (14 mat.)
  - `edge-west`: High `657 266` / Low `137 008` tris (14 mat.)
  - `edge-east`: High `1 151 700` / Low `204 402` tris (1 mat.)
  - `edge-south`: High `1 757 170` / Low `338 382` tris (1 mat.) — maksimum, mieści się w hipotezach `docs/06` §6 (`≤ 2 mln` High / `≤ 400–600 tys.` Low)
  - `edge-north`: High `532 122` / Low `97 302` tris (14 mat.)
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **`75 passed, 2 skipped` w `93,75 s`**.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. Wspólny odbiór narożnika `05–06–07` (`E 787211, N 601343`) z kabiny i z góry po wygenerowaniu `dw676-suprasl-07` (`no_standalone_start: true` — tylko streaming). Sprawdzić skarpę `verge_grass` (`max 0,40 m`, 21 trójkątów) w pobliżu narożnika NW, rów, rzędne i oznakowanie.
3. Decyzja lidera ws. flagi `water=True` dla cieku Pilnica (`stream` ×3 w buforze +50 m) w `tools/worldgen/regions.py`.
4. Rzeczywisty pomiar wydajności i pamięci na docelowym PC po imporcie Win64 (powyższe liczby klatek są estymacją generatora).
