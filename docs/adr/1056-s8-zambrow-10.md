# 1056 — S8 Jeżewo – Zambrów, odcinek 10 (`s8-zambrow-10`)

20.12.2026 • karta `tile-s8-zambrow-10-s25` • plan `d67-etap8` • status: `definition_only` do odbioru Win64

## Zakres i dane wejściowe

- Siatka ADR 0203, komórka `(-21, -5)`, EPSG:2180 bbox `[733963, 584959, 736011, 587007]` (2048 × 2048 m), kotwica `(734987.0, 585983.0)`, `origin.z = 122.75 m` (PL-EVRF2007-NH). Powiat rdzenia: TERYT `2014` (otoczenie `far_field`: `2002`, `2013`, `2014`).
- Izolacja: junctiony `Data/raw/{derived,gugik,osm}` odpięte (`cmd /c rmdir`), prywatny staging z `F:\kamion-archiwum\cache-prep\s8-zambrow-10` przez `--offline-index`. Zgodność SHA-256 i rozmiarów względem `Data/SourceManifests/`: **18/18 OK, bad=0** (`artifacts/tile-s8-zambrow-10-s25/sha-check.log`). Brak `sources.authored.json` (niepotrzebny pin roku NMT).
- Zgodność roczników i SHA-256 rastrów na szwach z `s8-zambrow-09` i `s8-zambrow-11`:
  - NMT 1 m `2025-05-01` (`N-34-105-D-b-4-4`, `N-34-105-D-d-2-2`, `N-34-106-C-a-3-3`, `N-34-106-C-c-1-1`): identyczne SHA na `09∩10` (`b-4-4`, `a-3-3`) i `10∩11` (`b-4-4`, `d-2-2`).
  - ORTO 0,25 m RGB `2024-05-27` (te same 4 arkusze): identyczne SHA na `09∩10` i `10∩11`.
- Okno OSM `podlaskie-261108`: `BBOX_WGS84 = (22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń (`lon [22.49424, 22.52627]`, `lat [53.07773, 53.09701]`) oraz otoczenie ±4200 m (`lon [22.42864, 22.59203]`, `lat [53.03816, 53.13653]`).
- Pokrycie: `heightmap_2049.r16` (`missing_samples: 0`, zakres `115.64–143.42 m`, średnia `128.696 m`, `sha256_r16: eefe79e8cb1231f7...`), `ortho_0p25m.tif` (`8192×8192`, `missing_pixels: 0 / 67 108 864`, `sha256: 85afdc6ae7a4379a...`).
- Flagi rejestru: brak flag `rail`/`water` w rejestrze (`regions.py` nie modyfikowano). Audyt surowego OSM PBF w rdzeniu: kolej `0`, cieki `stream: 5`, `ditch: 4` (w tym `3` przepusty), `natural=water: 1` (bez modyfikacji rejestru — do ewentualnej decyzji lidera o włączeniu wody).

## Wyniki generatora, szwów i audytu OSM

- `build_region.py --region s8-zambrow-10 --offline-index` (`1m50s`, exit 0): **55 węzłów**, **57 krawędzi** (`10 824.12 m`: `motorway` 11 / `1 785.10 m`, `motorway_link` 4 / `852.75 m`, `tertiary` 15 / `4 239.77 m`, `unclassified` 12 / `3 324.30 m`, `secondary` 13 / `318.29 m`, `service` 2 / `303.91 m`; `oneway: yes=29, no=28`), **222 budynki** (`bdot10k_storeys: 202`, `default: 20`, `LoD1/LoD2: 0`).
- **Ten sam rozjazd UUID powiatu `2014`**, co opisany w ADR 1057 (`s8-zambrow-11`): `BDOT10k 2024` ma UUID `31aec9b5-357c-11ef-...` (`202` budynki), podczas gdy `citygml_lod1_628bbc36d428d387.pkl` (`202` wpisy) i `citygml_lod2_ee92eed21f8930b9.pkl` (`177` wpisów) mają `1E5F931E-...` → **0 trafień** (również bez uwzględnienia wielkości liter). W `far_field` na `1 065` budynków użyto `2` wysokości z `gugik-lod1-measuredHeight` (`616` BDOT storeys, `447` OSM storeys).
- Węzły brzegowe: **19** (`N: 7`, `W: 9`, `E: 2`, `S: 1`). Porównanie szwów S8 z planem (`Data/Plans/d67-etap8/szwy.csv`) oraz ADR 1055 (`09`) / ADR 1057 (`11`):

| Szew / kierunek | Węzeł | EPSG:2180 (graf) | `z_terrain` [m] | Δ vs plan [mm] | Pasy / prędkość | Kąt [°] (plan) |
|---|---|---|---|---|---|---|
| `09 → 10` tam (N) | `Bw561339896:...:0s` | `734677.936, 587007.000` | `127.60` | `0.347` | `2` / `120` | `69.15` (`69.15`) |
| `09 → 10` powrót (N) | `Bw743441559:...:0e` | `734731.764, 587007.000` | `126.92` | `0.198` | `2` / `120` | `70.88` (`70.88`) |
| `10 → 11` tam (W) | `Bw630342475:...:0e` | `733963.000, 586537.794` | `132.17` | `0.447` | `3` / `120` | `45.46` (`45.47`) |
| `10 → 11` powrót (W) | `Bw461135555:...:0s` | `733963.000, 586510.848` | `131.84` | `0.175` | `2` / `120` | `45.67` (`45.67`) |

- Rozstawy jezdni S8: N `53.8280 m` (plan `53.829 m`), W `26.9460 m` (plan `26.945 m`). Węzeł `via` (`n2709163977`): `(734253.702, 586783.350)`, `z_terrain=132.52 m`, Δ=`0.590 mm`.
- Przejazdy jednokierunkowe (`oneway=yes` respektowane):
  - **tam (`09 → 11`)**: `861.920 m`, `5` krawędzi, `rev_possible=False` (`check_route`: `trasa OK (6 węzłów)`, `export-route`: `432` pkt / `863 m`).
  - **powrót (`11 → 09`)**: `923.184 m`, `6` krawędzi, `rev_possible=False`.
- **Mosty/wiadukty (2 na S8, `bridge=yes`, `layer=1`)**: `w296987202` (tam, OSM `50.13 m`, wygenerowany `span_m: 49.9`, `1` podpora) oraz `w630342477` (powrót, OSM `48.09 m`, wygenerowany `span_m: 47.4`, `1` podpora). `hero_bridges`: brak (`applied: [], stale: []`).
- **Ograniczenia HGV, skręty, budowy, słupki**: `0` dróg `construction`/`proposed` w buforze +50 m; `1` słupek kilometrowy (`S8n`, `15`, `(734194.4, 586724.6)`). W rdzeniu: `11` krawędzi `motorway` z `maxaxleload=11.5`, `toll:hgv=yes`; `1` krawędź `service` z `access=destination`. Brak `hgv=no`, `maxweight`, `maxheight`, `maxwidth`, `maxlength` i brak otagowanych węzłów — nośność i skrajnia wiaduktów oraz lokalne ograniczenia pozostają `UNVERIFIED`. `turn_restrictions.json`: `3` relacje OSM (`12093897 only_right_turn`, `12093899 only_straight_on`, `12093900 only_straight_on`, wszystkie `hgv_only: false`; w KRTG: `via-node: 2`, `unmapped: 1`).

## Świat, QA, budżety i kontrola wizualna orto vs GLB

- `build_world.py --region s8-zambrow-10 --context --refresh-restrictions` (`1061.8 s`, exit 0; slot `heavy` zajęty i zwolniony w `finally`, łącznie `1204.2 s`):
  - **64 chunki GLB**: High `427 701 948 B` (`407.89 MiB`), Low `142 087 704 B` (`135.51 MiB`); `far_field.glb` `3 836 696 B` (`55 554` tris), `far_field.low.glb` `333 848 B` (`6 193` tris).
  - `s8-zambrow-10_route.bytes`: `8 369 B` (`8.2 KB`, KRTG v2; nie commitowany zgodnie z ADR 0166 i zakresem oddania).
  - Budynki w `world`: `shed: 153`, `house: 49`, `office: 20`, `docks: 0`.
  - `field_crops`: `207 032` tris (18 chunków z kartami); `verge_flora`: `12 288` tris.
  - `road_clearance`: `7 012` sprawdzonych, `7` przesuniętych, `1` obniżony, `7` przesuniętych+obniżonych, `6` usuniętych w trakcie, `removed_final: 0`, `violations_after: 0`.
- **QA**:
  - `road_consistency_qa.json`: **`0` przypadków (`count: 0`, `on_route: {}`)** — sprawdzono `29 999` próbek pasa, `363` obiekty.
  - `terrain_walls_qa.json`: **`4` ściany > 0.15 m** (`max_m: 0.5`, wszystkie `steep_grass:verge_grass` na krawędzi W przy `e = -1023.9…-1023.6`, `n = 539.0…539.3`, `c:w461135555`).
  - `roads_qa.json`: `42` łańcuchy, `grade_over_limit: []`, `axis_smoothing_deviation_m`: `p50: 0.0`, `p95: 1.625`, `max: 4.451 m`.
- **Estymacja budżetowa kamer** (`streetscape_qa.json`, `13` kamer, progi `docs/06` §6):
  - High max: **`811 962` tris** (`route_s0431`, `23` mat.) — poniżej 1,5–2 mln.
  - Low max: **`250 599` tris** (`route_s0431`, `23` mat.) — poniżej 400–600 tys.
- **Testy budżetowe GIS** (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **`75 passed, 2 skipped` (`158.24 s`)**.
- **Nawisy GLB poza `[-1024, +1024]`** (układ `glTF(x,y,z) = (-E, U, N)`, `67` wpisów):
  - Szew **N `09/10` (`chunk_2_0.glb`, `z > +1024`)**: `terrain_grass: 9.32 m`, `collision_grass: 8.62 m`, `verge_tufts: 7.90 m`, `verge_grass: 7.70 m`, `shoulder_gravel: 6.46 m`, **`road_asphalt: 5.76 m`**, `collision_asphalt: 5.76 m`, `barrier_steel: 5.61 m` (lustrzany odpowiednik nawisu w `s8-zambrow-09`). `chunk_3_0.glb`: `terrain_grass: 4.64 m`, `curb_concrete: 2.75 m`, `road_asphalt: 2.60 m`.
  - Szew **W `10/11` (`chunk_0_1.glb`, `x > +1024`)**: **`barrier_steel: 6.22 m`**, `collision_steel: 6.20 m`, `terrain_grass: 0.75 m`, `road_asphalt: 0.27 m`.
  - Zabudowa/działki na krawędziach: `chunk_7_6.glb` (E, `x < -1024`): `plot_kit/collision_fence: 22.08 m`, `brick_red/collision_building: 14.23 m`; `chunk_5_0.glb` (N, `z > +1024`): `brick_red/collision_building: 17.38 m`.
- **Kontrola wizualna `junction_topview.py`** (`5` par `[ortofoto | GLB]`, `artifacts/tile-s8-zambrow-10-s25/junctions/`):
  - `j1_seam_north_s8.jpg`: oś, rozstaw i kąty S8 zgodne z orto; wyraźnie widoczny skośny nawis pasów/poboczy/barier poza północną krawędzią kafla.
  - `j2_seam_west_s8_bridges.jpg`, `j3_interchange_roundabouts.jpg`: bardzo wierny układ węzła „sztanga” (dwa ronda, łącznice, oba wiadukty S8 nad DW679, P-21 na wschodnich klinach); na zachodniej krawędzi widoczne wystające bariery stalowe (`6.22 m`), a na górnym klinie rozjazdu brakuje P-21 (obecnego na orto).
  - `j4_s8_via_mid.jpg`: świetna zgodność obu jezdni, łącznic, strzałek `P-8` i wyłączeń `P-21`; na orto w pasie rozdziału przejazd awaryjny (w GLB ciągła bariera).
  - `j5_village_east_junction.jpg`: zgodne skrzyżowanie T i łuk drogi lokalnej; odnoga zachodnia i odcinek południowy w GLB ciemnym asfaltem, na orto bardzo jasne/szutrowe.

## Decyzja i otwarte

Przyjąć kafel jako `definition_only` + gotowe produkty GIS offline. **Import Win64 oraz visual-qa w silniku (High `clear` i `overcast`) nie były wykonywane — odbiór playera oczekujący na uzgodnienie z liderem.**

Otwarte przed publikacją:
1. Odbiór Win64 wspólnie z `s8-zambrow-09` i `s8-zambrow-11` (High `clear` i `overcast`): skośne nawisy pasów/barier na szwie N `09/10`, nawis `barrier_steel` `6.22 m` na szwie W `10/11`, skrajnia i podpory dwóch wiaduktów S8 (`296987202`, `630342477`).
2. Dopasowanie przestrzenne fallback dla wysokości LoD1 2024 / LoD2 2017 w powiecie `2014` (rozjazd UUID między BDOT10k 2024 a CityGML).
3. Decyzja lidera ws. ewentualnej flagi `water` w `regions.py` (`stream: 5`, `ditch: 4`, `natural=water: 1` w OSM rdzenia).
4. `axis_smoothing_deviation_m.max = 4.451 m` (`p95: 1.625 m`) oraz `4` ściany `verge_grass` `0.5 m` na krawędzi W (`c:w461135555`) do weryfikacji w silniku.
5. Brakujące P-21 na północnym klinie rozjazdu (`j2`) oraz weryfikacja nawierzchni lokalnych dróg (`j5`).
6. Rzeczywista nośność wiaduktów S8 i ograniczenia HGV przy węźle pozostają `UNVERIFIED`.
