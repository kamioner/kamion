# 1055 — S8 Jeżewo – Zambrów, odcinek 9 (`s8-zambrow-09`)

20.12.2026 • karta `tile-s8-zambrow-09-s25` • plan `d67-etap8` • status: `definition_only` do odbioru Win64

## Zakres i dane wejściowe

- Siatka ADR 0203, komórka `(-21, -4)`, EPSG:2180 bbox `[733963, 587007, 736011, 589055]`, kotwica `(734987.0, 588031.0)`, `origin.z = 117.44 m` (PL-EVRF2007-NH). Powiat rdzenia: TERYT `2014` (otoczenie dalekiego planu: `2002`, `2013`, `2014`).
- Izolacja: junctiony `Data/raw/{derived,gugik,osm}` odpięte (`cmd /c rmdir`), prywatny staging z `F:\kamion-archiwum\cache-prep\s8-zambrow-09` przez `--offline-index`. Zgodność SHA-256 i rozmiarów względem manifestów: **18/18 OK** (`sha-check.log`). Brak `sources.authored.json`.
- Roczniki rastrów zgodne z sąsiadami `s8-zambrow-08` i `s8-zambrow-10`: NMT 1 m `2025-05-01` (`N-34-105-D-b-4-2`, `-4-4`, `N-34-106-C-a-3-1`, `-3-3`), ORTO 0,25 m `2024-05-27` (te same 4 arkusze). Okno OSM `podlaskie-261108` (`BBOX_WGS84 = (22.19, 52.96, 23.65, 53.66)`) pokrywa otoczenie ±4200 m (`lon [22.43010, 22.59357]`, `lat [53.05654, 53.15492]`).
- Pokrycie: `heightmap_2049.r16` (8 396 802 B, `missing_samples: 0`, zakres `109.91–131.41 m`, średnia `118.486 m`), `ortho_0p25m.tif` (15 190 735 B, `8192×8192`, `missing_pixels: 0 / 67 108 864`). Woda ADR 0210 włączona.

## Wyniki generatora i szwów

- `build_region.py --region s8-zambrow-09 --offline-index`: **57 węzłów**, **52 krawędzie** (`13 159.24 m`: `motorway` 7 / `2 723.7 m`, `tertiary` 15 / `4 638.9 m`, `unclassified` 17 / `3 950.7 m`, `service` 12 / `1 648.1 m`, `residential` 1 / `197.7 m`), **156 budynków** (`141` `bdot10k_storeys`, `15` `osm/default`, `0` LoD1 w rdzeniu; w dalekim planie `5` z `gugik-lod1-measuredHeight` na `1 047` obiektów).
- Węzły brzegowe: 17 (`W: 4`, `E: 5`, `S: 7`, `N: 1`). Porównanie szwów S8 z planem (`Data/Plans/d67-etap8/szwy.csv`):

| Szew / kierunek | Węzeł | EPSG:2180 (graf) | `z_terrain` [m] | Δ vs plan [mm] | Kąt od normalnej [°] |
|---|---|---|---|---|---|
| `08 → 09` tam (E) | `Bw519311370:...:0s` | `736011.000, 587400.524` | `120.51` | `0.274` | `16.81` (plan `16.81`) |
| `08 → 09` powrót (E) | `Bw441007387:...:0e` | `736011.000, 587381.188` | `120.53` | `0.386` | `16.58` (plan `16.58`) |
| `09 → 10` tam (S) | `Bw561339896:...:0e` | `734677.936, 587007.000` | `127.60` | `0.347` | `69.15` (plan `69.15`) |
| `09 → 10` powrót (S) | `Bw743441559:...:0s` | `734731.764, 587007.000` | `126.92` | `0.198` | `70.88` (plan `70.88`) |

- Rozstawy jezdni S8 na krawędziach: E `19.336 m` (plan `19.335 m`), S `53.828 m` (plan `53.829 m`).
- Przejazdy jednokierunkowe (`oneway=yes` respektowane): tam `08→10` OK (5 węzłów, `1 390.49 m`, `check_route` exit 0, `export-route`: 696 pkt / `1 391 m`), powrót `10→08` OK (4 węzły, `1 333.24 m`).
- Mosty (5 w grafie, `bridge=yes`, `layer=1`): S8 `w743441560` (`36.89 m`), S8 `w743441558` (`37.02 m`), wiadukt `tertiary` `w441897731` nad S8 (`85.14 m`), lokalne `w1078586970` (`7.98 m`) i `w633345031` (`5.30 m`).
- Ograniczenia HGV i skrętu: `0` relacji skrętu OSM (`turn_restrictions.json`), `0` dróg `construction`/`proposed` przecinających kafel. Na wszystkich 7 krawędziach S8: `maxaxleload=11.5`, `toll:hgv=yes`; na `w417266597` (`tertiary`): `maxaxleload=11.5`. Brak `hgv=no`, `maxweight`, `maxheight`. Nośność obiektów inżynierskich i oznakowanie terenowe `UNVERIFIED`.

## Świat, QA i kontrola wizualna orto vs GLB

- `build_world.py --region s8-zambrow-09 --context --refresh-restrictions` (`766.9 s`, exit 0): **64 chunki GLB** — High `391 650 428 B` (`373.51 MiB`), Low `120 245 048 B` (`114.67 MiB`); `far_field.glb` `2 745 088 B` (`38 638` tris), `far_field.low.glb` `285 704 B` (`4 945` tris); `s8-zambrow-09_route.bytes` `6 537 B` (`KRTG v2`).
- Estymacja budżetowa kamer (`streetscape_qa.json`, 9 kamer): High max **`1 008 237` tris** (`route_s0417`), Low max **`331 536` tris** (`route_s0417`) — poniżej progów `PERFORMANCE_BUDGETS` i hipotez `docs/06`.
- `terrain_walls_qa.json`: `0` ścian `> 0.15 m` (max `0.0 m`). `road_consistency_qa.json`: `6` przypadków (`lane_blind_end: 4`, `obstacle_in_lane: 2` na krawędzi S `n = -1023.95 / -1023.96`), **`0` na trasie**. `water_qa.json`: `14` zbiorników, `9` cieków, `1` pominięty (`osm:way/1479614389:0`, `intermittent=yes`), szwy wody N `Δ=0.105 m` / `0.040 m`, S `Δ=0.024–0.029 m`. `embankment_check`: `max_drop_m = 4.77 m` (p95 `4.74 m`, 3 strony poza terenem zabudowanym). `pole_footing_steps`: max `0.8 m` (`lamp_8m` przy moście `w1078586970`).
- **Kontrola `junction_topview.py`** (`5` par `[ortofoto | GLB]`, `artifacts/tile-s8-zambrow-09-s25/junctions/`):
  - `j1_seam_east_s8_bridges.jpg`: zgodna oś S8 i oba mosty nad ciekiem. Na południe od S8 jest **luka w OSM ok. 91,6 m** między `w1195205545` i `w1421092983` (nie uzupełniano ręcznie z samego orto).
  - `j2_seam_south_s8.jpg` + `check_overhang.py`: **krytyczne do odbioru `09 / 10`** — skośne końce pasów wychodzą poza granicę kafla `N = -1024 m` (`chunk_2_7.glb`: `road_asphalt` `5.61 m`, `shoulder_gravel` `6.31 m`, `terrain_grass` `9.16 m`; `chunk_3_7.glb`: `road_asphalt` `5.84 m`, `shoulder_gravel` `6.55 m`, `verge_grass` `9.43 m`, `curb_concrete` `3.22 m`). Dodatkowo na E `chunk_7_6.glb` `barrier_steel` `1.94 m` i na N `chunk_1_0.glb` `barrier_steel` `2.42 m`.
  - `j3_bridge_tertiary_over_s8.jpg`: wiadukt `w441897731`, przejście `P-10` i chodniki zgodne z orto; droga boczna na pd. ma materiał asfaltu zamiast jasnej nawierzchni z orto (tag OSM `surface=asphalt`).
  - `j4_north_bridge_633345031.jpg`, `j5_village_bridge_1078586970.jpg`: zgodna geometria osi i mostów; podejście południowe do `w1078586970` asfaltowe (na orto jasny tłuczeń).
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **`75 passed, 2 skipped` (`118.32 s`)**.

## Decyzja i otwarte

Przyjąć kafel jako `definition_only` + gotowe produkty GIS offline. **Nie wykonywano importu Unity Win64 ani visual-qa w silniku** (oczekuje na uzgodnienie z liderem). Przed publikacją wymagany jest odbiór Win64 (High `clear` i `overcast`) wspólnie z `s8-zambrow-08` i `s8-zambrow-10`, ze szczególnym sprawdzeniem skośnych nawisów GLB na szwie `09 / 10`, bariery przy krawędziach E/N oraz weryfikacji fizycznych skrajni i nośności mostów.
