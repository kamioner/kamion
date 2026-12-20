# ADR 1062 — region `s8-zambrow-19`: korytarz S8 Jeżewo – Zambrów, odcinek 19 (etap 8)
Status: Proposed (zadanie `tile-s8-zambrow-19-s25`, gałąź `tile-s8-zambrow-19-s25`), 2026-12-20. Do scalenia przez lidera.
Powiązane: plan `Data/Plans/d67-etap8/PLAN.md`, ADR 0166 (potok dla regionu ≠ C), ADR 0203 (siatka kafli 2048 m), ADR 0209 (pin rocznika NMT), ADR 0231 §5a (`no_standalone_start`), ADR 0960 (luki NMT i PRG).

## Kontekst
Kafel `s8-zambrow-19` jest 19. z 23 nowych odcinków etapu 8 planu Podlasia (korytarz S8 Jeżewo – Zambrów). Zależność kolejki: `s8-zambrow-18` (gotowy w repozytorium). Zapisany wcześniej jako `definition_only: true` w `Data/Regions/s8-zambrow-19/region.yaml`.
Ze względu na długość odcinka S8 w kierunku domyślnej trasy (`417,134 m` < `450 m` wg ADR 0231 §5a) kafel zachowuje flagę `no_standalone_start: true` w `route_endpoints.json`.
Dane wejściowe pochodziły z cache tylko do odczytu `F:\kamion-archiwum\cache-prep\s8-zambrow-19` i zostały skopiowane do prywatnego `Data/raw/{derived,gugik,osm}` tego worktree po odpięciu junctionów (`cmd /c rmdir`), bez modyfikacji wspólnych danych `main` i bez zapisu na `F:`.

## Decyzja i wykonanie
1. **Parametry kafla**: siatka ADR 0203, komórka `(-27, -8)`, EPSG:2180 `[721675.0, 578815.0, 723723.0, 580863.0]` (2048 × 2048 m), kotwica `origin = (722699.0, 579839.0, 127.88)` m PL-EVRF2007-NH. Powiat rdzenia `2014` (powiat zambrowski); otoczenie `far_field` korzysta dodatkowo z paczek powiatu `2007` (łomżyński).
2. **Staging offline i SHA-256**: skopiowano 15 plików (`493,88 MiB`) z cache do prywatnego `Data/raw`. Weryfikacja względem manifestów (`wave-offline-nmt-s8-zambrow-19`, `wave-offline-orto-s8-zambrow-19`, `gugik-bdot10k-{2007,2014}`, `gugik-lod1-2024-{2007,2014}`, `gugik-lod2-2017-{2007,2014}`, `gugik-prg-powiaty-s8`, `osm-geofabrik-podlaskie`): **16/16 OK, 0 FAIL**. Brak `sources.authored.json` (niepotrzebny pin NMT). Wszystkie 4 arkusze NMT pochodzą z jednej daty (`2025-05-01`), wszystkie 4 arkusze ORTO z `2024-05-27` — brak styku różnych roczników wewnątrz kafla.
3. **Potok świata** (offline, `wgpy.cmd`):
   - `ingest.py --region s8-zambrow-19` zwrócił oczekiwane `accepted offline index; run build_region.py --offline-index`.
   - `build_region.py --region s8-zambrow-19 --offline-index` (`48 s`): 28 węzłów, 23 krawędzie (`7597,31 m` dróg), 218 budynków. Teren: 2049 × 2049, `missing_samples: 0`, zakres `117,82–137,47` m (średnia `129,13` m, `offset_m: 116.0`, `span_m: 23.0`). ORTO: 8192 × 8192, `missing_pixels: 0 / 67 108 864`.
   - `build_world.py --region s8-zambrow-19 --check-route`: `trasa OK (2 węzłów)`.
   - Pod blokadą `unity-slot.ps1 -Acquire -Pool heavy -Owner tile-s8-zambrow-19-s25` (zwolnioną w `finally`): `build_world.py --region s8-zambrow-19 --context --refresh-restrictions` (`785,5 s`) + `export-route.py --region s8-zambrow-19`.
   - Wyprodukowano 64 chunki GLB (`386,37 MiB` High / `129,75 MiB` Low, `56 448` instancji), `far_field.glb` (`3,45 MiB`, `49 766` tris High) i `far_field.low.glb` (`0,42 MiB`, `6 871` tris Low, `623` zachowane / `945` źródłowe budynki w otoczeniu, `0` słupów WN / `0` niepodłączonych), `route_start.json` (`209` punktów, `417 m`), KRTG v2 `s8-zambrow-19_route.bytes` (`3072 B`, niecommitowany jak w ADR 0166).
4. **Kontrola szwów, mostów, HGV i stanu budowy** (na `roads.graph.json`, sąsiednim `s8-zambrow-18` i surowym OSM `podlaskie-261108.osm.pbf`):
   - **Szew wschodni (`s8-zambrow-18 / 19`, E = 723723)**:
     - **8/8 dróg** przecinających krawędź `x = 723723` (`motorway` ×2, `tertiary`, `residential`, `unclassified`, `service` ×2 — plus jedna droga `service`) zgadza się **0,000 m** między `s8-zambrow-18` i `s8-zambrow-19` (identyczne `osm_way`, `z_terrain`, `highway`, `lanes`, `oneway`, `surface`, `angle_deg`).
     - tam: plan `(723723.000000, 579085.566262)`, graf `(723723.000, 579085.566)`, `delta_plan = 0,000262 m`, `delta_18_19 = 0,000 m`, `way=461156605`, `motorway S8`, 2 pasy, `oneway=yes`, kąt `40,34°`, `z_terrain = 135,01 m`.
     - powrót: plan `(723723.000000, 579060.724897)`, graf `(723723.000, 579060.725)`, `delta_plan = 0,000103 m`, `delta_18_19 = 0,000 m`, `way=461156606`, `motorway S8`, 2 pasy, `oneway=yes`, kąt `40,57°`, `z_terrain = 134,87 m`.
     - rozstaw osi na krawędzi: `24,841 m` (plan `24,841 m`).
     - Uwaga: `heightmap_2049.r16` dla `s8-zambrow-18` nie był obecny lokalnie ani w `main` — porównano rzędne węzłów brzegowych `z_terrain` (`135,01 / 134,87 m`, identyczne w obu grafach).
   - **Szew południowy (`s8-zambrow-19 / 20`, S = 578815)**:
     - tam: plan `(723405.521431, 578815.000000)`, graf `(723405.521, 578815.000)`, `delta_plan = 0,000431 m`, `way=461156605`, `motorway S8`, 2 pasy, `oneway=yes`, kąt `49,59°`, `z_terrain = 131,29 m`.
     - powrót: plan `(723434.339381, 578815.000000)`, graf `(723434.339, 578815.000)`, `delta_plan = 0,000381 m`, `way=461156606`, `motorway S8`, 2 pasy, `oneway=yes`, kąt `49,79°`, `z_terrain = 131,47 m`.
     - rozstaw osi na krawędzi: `28,818 m` (plan `28,818 m`).
   - **Mosty / wiadukty**: **0** w kaflu.
   - **HGV / ograniczenia**: `0` krawędzi z `hgv=no`, `maxweight`, `maxheight`, `maxlength` lub `access=no`. Na obu jezdniach `motorway` (S8: `461156605` `417,13 m`, `461156606` `379,09 m`): `maxspeed=120`, `maxaxleload=11.5` (OSM) oraz `toll:hgv=yes` (`authored_override`). Relacje ograniczeń skrętu OSM: `0`.
   - **Stan budowy / flagi rejestru**: `0` dróg `construction` i `0` `proposed`, `0` obszarów `landuse`, `0` punktów OSM (`crossing`/`traffic_signals`) w kaflu. Brak flag `rail`/`water` w rejestrze zgodny z charakterem kafla (w `streetscape_qa.json` występują drobne trójkąty `water` w kadrze pochodzące z małych stawów/rowów BDOT10k w północno-wschodniej zabudowie — max `27 128` tris High / `0` Low).
   - **Klasy dróg (długości)**: `tertiary` `3636,02 m` (7 kraw.), `unclassified` `2280,39 m` (8), `service` `834,22 m` (5), `motorway` `796,22 m` (2), `residential` `50,46 m` (1).
   - **Wyposażenie**: bariery `embankment 662 m`, `median 783 m` (`bridge 0`, `approach 0`, `pier 0`), ekrany akustyczne `0 m`, latarnie `215` (`lamp_8m: 64`, `lamp_9m: 99`, `lamp_old_concrete_9m: 21`, `lamp_old_steel_8m: 31`), `props_off_carriageway: moved 3, still_on_road 0`, `pole_footing_steps: 51, max 0,15 m`.
5. **Kontrola wizualna z góry** (`artifacts/tile-s8-zambrow-19-s25/`):
   - Wygenerowano i obejrzano `ortho_graph_overview.jpg` oraz 4 pary `[ortofoto 2024 | geometria GLB]` z `junction_topview.py` (`Data/Regions/s8-zambrow-19/junction_checks.authored.json`): `seam_18_19.jpg`, `seam_19_20.jpg`, `s8_mid_corridor.jpg`, `junction_north_local.jpg`.
   - Obie jezdnie S8 w narożniku SE, równoległa `tertiary` (NW), `service` (SE) i skrzyżowanie lokalne NE są dokładnie wyrównane z ortofoto 2024.
   - Drobne obserwacje (nieblokujące): (a) na `seam_18_19.jpg` i `seam_19_20.jpg` krótki koniec pomarańczowej bariery stalowej wystaje minimalnie poza krawędź cięcia kafla (do sprawdzenia po połączeniu sąsiadów; koreluje z `marking_off_carriageway` ×2 i `obstacle_in_lane` ×2 tuż przy krawędzi `e=1023.9` / `n=-1023.83`); (b) równoległa droga `service` (`688420893`) po stronie SE zmienia materiał ze żwirowego na asfaltowy w środku kafla (na ortofoto 2024 cała wygląda jak jasna droga utwardzona/żwirowa).

## Otwarte problemy / obserwacje dla lidera
1. **0/218 dopasowań LoD1/LoD2 w powiecie 2014 (potwierdzenie znaleziska z ADR 1060)**: `buildings.geojson` ma `bdot10k_storeys: 209`, `default: 9`, **`height_lod1_2024_m: 0`**, **`height_lod2_2017_m: 0`** (zakres `4,50–10,50 m`, mediana `4,50 m`). Przyczyna jak w ADR 1060: BDOT10k 2014 używa UUID `LOKALNYID`, CityGML używa HEX `buildingId`. Nie zmieniano wspólnego `tools/worldgen/buildings.py` poza zakresem zadania — zalecane osobne zadanie na fallback przestrzenny IoU.
2. **Import Win64 i visual-qa playera (High clear / overcast)**: zgodnie z zadaniem po uzgodnieniu z liderem — **oczekujący**. Plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-19_route.bytes` wygenerowany lokalnie, niecommitowany (jak w ADR 0166).
3. **Spójność nawierzchni**: `terrain_walls > 0,15 m`: **0** (`max 0,0 m`, 8 `steep_grass` na poboczu `w288083671` poza trasą, `max 0,584 m`); `road_consistency`: **7** przypadków (`lane_blind_end: 3`, `marking_off_carriageway: 2`, `obstacle_in_lane: 2`), **0 na trasie**.
4. **Krótki odcinek S8**: `no_standalone_start: true` (417,13 m < 450 m wg ADR 0231 §5a) — kafel wyłącznie do streamingu z `s8-zambrow-18` i `s8-zambrow-20`.

## Budżet i testy
- Szacunek klatki z `streetscape_qa.json` (7 kamer, najcięższa `route_s0070`):
  - High: max **`645 375`** tris (hipoteza `docs/06` §6: ≤ 1,5–2 M), `43` materiały.
  - Low: max **`146 693`** tris (hipoteza `docs/06` §6: ≤ 400–600 k), `43` materiały.
- Testy budżetowe pytest (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **`75 passed, 2 skipped in 106.52s`**.
- Pomiar na playerze Win64: **oczekujący** (bez importu Unity).
- Izolacja: `C:\Users\matma\Documents\Claude\kamion\Data\raw\derived\s8-zambrow-19` nie istnieje (`False`); prywatny `Data/raw/derived/s8-zambrow-19` zajmuje `596,08 MiB`.

## Odtworzenie
```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
# po stagingu z F:\kamion-archiwum\cache-prep\s8-zambrow-19 do prywatnego Data/raw:
& $wgpy tools/worldgen/build_region.py --region s8-zambrow-19 --offline-index
& $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-19 --check-route
pwsh -NoProfile -File scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-s8-zambrow-19-s25
try {
  & $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-19 --context --refresh-restrictions
  & $wgpy scripts/export-route.py --region s8-zambrow-19
} finally {
  pwsh -NoProfile -File scripts/unity-slot.ps1 -Release -Pool heavy -Owner tile-s8-zambrow-19-s25
}
& $wgpy tools/worldgen/qa/junction_topview.py --region s8-zambrow-19 --out artifacts/tile-s8-zambrow-19-s25/junctions
& $wgpy -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
