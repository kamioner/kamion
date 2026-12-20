# ADR 1060 — region `s8-zambrow-14`: korytarz S8 Jeżewo – Zambrów, odcinek 14 (etap 8)
Status: Proposed (zadanie `tile-s8-zambrow-14-s25`, gałąź `tile-s8-zambrow-14-s25`), 2026-12-20. Do scalenia przez lidera.
Powiązane: plan `Data/Plans/d67-etap8/PLAN.md`, ADR 0166 (potok dla regionu ≠ C), ADR 0203 (siatka kafli 2048 m), ADR 0209 (pin rocznika NMT), ADR 0960 (luki NMT i PRG).

## Kontekst
Kafel `s8-zambrow-14` jest 14. z 23 nowych odcinków etapu 8 planu Podlasia (korytarz S8 Jeżewo – Zambrów). Zależność kolejki: `s8-zambrow-13`. Zapisany wcześniej jako `definition_only: true` w `Data/Regions/s8-zambrow-14/region.yaml`.
Dane wejściowe pochodziły z cache tylko do odczytu `F:\kamion-archiwum\cache-prep\s8-zambrow-14` i zostały skopiowane do prywatnego `Data/raw/{derived,gugik,osm}` tego worktree po odpięciu junctionów (`cmd /c rmdir`), bez modyfikacji wspólnych danych `main` i bez zapisu na `F:`.

## Decyzja i wykonanie
1. **Parametry kafla**: siatka ADR 0203, komórka `(-24, -6)`, EPSG:2180 `[727819.0, 582911.0, 729867.0, 584959.0]` (2048 × 2048 m), kotwica `origin = (728843.0, 583935.0, 154.71)` m PL-EVRF2007-NH. Powiat rdzenia `2014` (powiat zambrowski); otoczenie `far_field` korzysta dodatkowo z powiatu `2013` (wysokomazowiecki).
2. **Staging offline i SHA-256**: skopiowano 15 plików (474,07 MiB) z cache do prywatnego `Data/raw`. Weryfikacja względem manifestów (`wave-offline-nmt-s8-zambrow-14`, `wave-offline-orto-s8-zambrow-14`, `gugik-bdot10k-{2013,2014}`, `gugik-lod1-2024-{2013,2014}`, `gugik-lod2-2017-{2013,2014}`, `gugik-prg-powiaty-s8`, `osm-geofabrik-podlaskie`): **16/16 OK, 0 FAIL**. Brak `sources.authored.json` (niepotrzebny pin NMT). Wszystkie 4 arkusze NMT pochodzą z jednego rocznika/dnia (`2025-05-01`), wszystkie 4 arkusze ORTO z `2024-05-27` — brak styku różnych roczników wewnątrz kafla.
3. **Potok świata** (offline, `wgpy.cmd`):
   - `ingest.py --region s8-zambrow-14` zwrócił oczekiwane `accepted offline index; run build_region.py --offline-index`.
   - `build_region.py --region s8-zambrow-14 --offline-index` (1m39s): 67 węzłów, 65 krawędzi (13 327,58 m dróg), 165 budynków. Teren: 2049 × 2049, `missing_samples: 0`, zakres `127,10–165,69` m (średnia `146,663` m, `offset_m: 126.0`, `span_m: 41.0`). ORTO: 8192 × 8192, `missing_pixels: 0 / 67 108 864`.
   - `build_world.py --region s8-zambrow-14 --check-route`: `trasa OK (10 węzłów)`.
   - Pod blokadą `unity-slot.ps1 -Acquire -Pool heavy -Owner tile-s8-zambrow-14-s25` (zwolnioną w `finally`): `build_world.py --region s8-zambrow-14 --context --refresh-restrictions` (573,5 s) + `export-route.py --region s8-zambrow-14`.
   - Wyprodukowano 64 chunki GLB (`397,35 MiB` High / `139,99 MiB` Low, `102 149` instancji), `far_field.glb` (`5,27 MB`, `79 069` tris High) i `far_field.low.glb` (`0,48 MB`, `9 094` tris Low, 957 budynków w otoczeniu, 18 słupów WN / 0 niepodłączonych), `route_start.json` (`1111` punktów, `2221,24 m`), KRTG v2 `s8-zambrow-14_route.bytes` (`5,9 KB`, niecommitowany jak w ADR 0166).
4. **Kontrola szwów, mostów, HGV i stanu budowy** (na `roads.graph.json` i surowym OSM `podlaskie-261108.osm.pbf`):
   - **Szew wschodni (`s8-zambrow-13 / 14`, E = 729867)**:
     - tam: plan `(729867.000000, 584357.844893)`, graf `(729867.000000, 584357.845000)`, `delta = 0,000107 m`, `way=441897728`, `motorway S8`, 2 pasy, `oneway=yes`, kąt `35,25°`, `z_terrain = 147,89 m`.
     - powrót: plan `(729867.000000, 584333.202055)`, graf `(729867.000000, 584333.202000)`, `delta = 0,000055 m`, `way=743438926`, `motorway S8`, 2 pasy, `oneway=yes`, kąt `36,46°`, `z_terrain = 147,89 m`.
     - rozstaw osi na krawędzi: `24,643 m` (plan `24,643 m`).
   - **Szew południowy (`s8-zambrow-14 / 15`, S = 582911)**:
     - tam: plan `(728183.550205, 582911.000000)`, graf `(728183.550000, 582911.000000)`, `delta = 0,000205 m`, `way=451776578`, `motorway S8`, 2 pasy, `oneway=yes`, kąt `48,34°`, `z_terrain = 149,72 m`.
     - powrót: plan `(728212.132121, 582911.000000)`, graf `(728212.132000, 582911.000000)`, `delta = 0,000121 m`, `way=451776571`, `motorway S8`, 2 pasy, `oneway=yes`, kąt `48,27°`, `z_terrain = 149,75 m`.
     - rozstaw osi na krawędzi: `28,582 m` (plan `28,582 m`).
   - **Mosty / wiadukty (3 pary, 6 krawędzi)**:
     - `543208457` (tam, `90,79 m`, `bridge=yes`) / `543208458` (powrót, `86,79 m`, `bridge=yes`) — przejazd nad drogą gruntową.
     - `688411444` (tam, `73,94 m`, `bridge=yes`) / `688411446` (powrót, `71,48 m`, `bridge=yes`) — przejście/ciek pod S8.
     - `372723839` (tam, `55,75 m`, `bridge=viaduct`) / `372723838` (powrót, `54,95 m`, `bridge=viaduct`) — wiadukt nad drogą lokalną tuż przy szwie południowym.
   - **HGV / ograniczenia**: `0` krawędzi z `hgv=no`, `maxweight`, `maxheight`, `maxlength`. Na `17/17` krawędziach `motorway` (S8): `maxaxleload=11.5` (OSM) oraz `toll:hgv=yes` (OSM + `authored_override: s8-etoll-mainline-to-choroszcz-dp2287b`). Dwie krótkie krawędzie `service` (`993357138`, `33,31 m`; `993357139`, `34,19 m`) mają `access=no`. Relacje ograniczeń skrętu OSM: `0`. Nośność konkretnych obiektów mostowych pozostaje `UNVERIFIED`.
   - **Stan budowy / flagi rejestru**: `0` dróg `construction` i `0` `proposed`, `0` obszarów `landuse`, `0` punktów OSM (`crossing`/`traffic_signals`) w kaflu. Brak flag `rail`/`water` zgodny z danymi.
   - **Klasy dróg (długości)**: `unclassified` `5169,75 m`, `motorway` `4404,16 m`, `tertiary` `2109,19 m`, `service` `1129,20 m`, `residential` `515,28 m`.
5. **Kontrola wizualna z góry** (`artifacts/tile-s8-zambrow-14-s25/`):
   - Wygenerowano i obejrzano `ortho_graph_overview.jpg` oraz 5 par `[ortofoto 2024 | geometria GLB]` z `junction_topview.py` (`Data/Regions/s8-zambrow-14/junction_checks.authored.json`): `seam_13_14.jpg`, `seam_14_15.jpg`, `bridge_1_yes.jpg`, `bridge_2_yes.jpg`, `bridge_3_viaduct.jpg`.
   - Obie jezdnie S8, ekrany akustyczne (`162 m` z OSM), bariery (`bridge 868 m`, `median 3913 m`, `embankment 2387 m`), drogi serwisowe i 3 pary mostów/wiaduktów są wyrównane z ortofoto 2024.
   - Drobne obserwacje z ortofoto (nieblokujące): (a) na `seam_14_15.jpg` krótki fragment pomarańczowej bariery stalowej wystaje minimalnie poza południową krawędź kafla — do sprawdzenia po dołączeniu `s8-zambrow-15`; (b) na `bridge_2_yes.jpg` równoległa droga lokalna po stronie SE jest na ortofoto węższa bez linii przerywanej, w grafie ma klasę `tertiary` z linią przerywaną; (c) na `bridge_3_viaduct.jpg` brak łukowych stożków/umocnień przyczółków (standard generatora).

## Otwarte problemy / obserwacje dla lidera
1. **0/145 dopasowań LoD1/LoD2 w powiecie 2014 (ważne!)**: W `Data/raw/derived/cache/` parser CityGML poprawnie odczytał `142` budynki LoD1 2024 (`measured_height`, `EPSG::2180/9651`) i `145` budynków LoD2 2017 (`roof_type`, `eave_z`, `EPSG::2180/PL-KRON86-NH`), lecz `tools/worldgen/buildings.py::merge` łączy wyłącznie po `LOKALNYID == buildingId`. W powiecie `2014` BDOT10k używa UUID (`31b13a93-357c-11ef-...`), a CityGML używa Oracle HEX (`1E5F931E-B2A0-7580-...`). Skutek: `buildings.geojson` ma `bdot10k_storeys: 145, default: 20`, a `0` wartości `height_lod1_2024_m` / `height_lod2_2017_m` (zakres `4,50–10,50 m`, mediana `4,50 m`). Prawdopodobnie dotyczy innych kafli powiatu 2014; nie zmieniano wspólnego `buildings.py` poza zakresem zadania — zalecane dopasowanie przestrzenne (fallback IoU) jako osobne zadanie.
2. **Import Win64 i visual-qa playera (High clear / overcast)**: zgodnie z zadaniem po uzgodnieniu z liderem — **oczekujący**. Plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-14_route.bytes` wygenerowany lokalnie, niecommitowany (jak w ADR 0166).
3. **Spójność nawierzchni**: `terrain_walls > 0,15 m`: **0** (`max 0,0 m`, 1 `steep_grass` na pasie pobocza poza trasą `max 0,537 m`); `road_consistency`: **5** przypadków (`lane_blind_end: 2`, `obstacle_in_lane: 3`), **0 na trasie**.
4. **Drobny szczegół słupów**: `pole_footing_steps: count 60, max 0,403 m` (3 `power_pole` z krokiem `0,256–0,403 m`).

## Budżet i testy
- Szacunek klatki z `streetscape_qa.json` (11 kamer, najcięższa `route_s0159`):
  - High: max **`1 714 462`** tris (hipoteza `docs/06` §6: ≤ 1,5–2 M).
  - Low: max **`497 714`** tris (hipoteza `docs/06` §6: ≤ 400–600 k).
- Testy budżetowe pytest (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **`75 passed, 2 skipped in 80.46s`**.
- Pomiar na playerze Win64: **oczekujący** (bez importu Unity).
- Izolacja: `C:\Users\matma\Documents\Claude\kamion\Data\raw\derived\s8-zambrow-14` nie istnieje (`False`); prywatny `Data/raw/derived/s8-zambrow-14` zajmuje `628,06 MiB`.

## Odtworzenie
```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
# po stagingu z F:\kamion-archiwum\cache-prep\s8-zambrow-14 do prywatnego Data/raw:
& $wgpy tools/worldgen/build_region.py --region s8-zambrow-14 --offline-index
& $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-14 --check-route
pwsh -NoProfile -File scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-s8-zambrow-14-s25
try {
  & $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-14 --context --refresh-restrictions
  & $wgpy scripts/export-route.py --region s8-zambrow-14
} finally {
  pwsh -NoProfile -File scripts/unity-slot.ps1 -Release -Pool heavy -Owner tile-s8-zambrow-14-s25
}
& $wgpy tools/worldgen/qa/junction_topview.py --region s8-zambrow-14 --out artifacts/tile-s8-zambrow-14-s25/junctions
& $wgpy -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
