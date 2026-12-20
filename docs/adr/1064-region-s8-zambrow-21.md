# ADR 1064 — region `s8-zambrow-21`: S8 Jeżewo – Zambrów, odcinek 21 (etap 8)
Status: Proposed (zbudowany offline bez importu Win64, gałąź `tile-s8-zambrow-21-s25`), 2026-12-20. Do scalenia i odbioru w playerze przez lidera.
Powiązane: plan `Data/Plans/d67-etap8/PLAN.md`, ADR 0166, ADR 0203 (siatka kafli), ADR 0209, ADR 0210 (woda), ADR 0231 (`no_standalone_start`), ADR 0960.

## Kontekst
Kafel `s8-zambrow-21` jest 21. nowym kaflem korytarza etapu 8 planu Podlasia (`d67-etap8`, S8 Jeżewo – Zambrów). Zależność kolejki: `s8-zambrow-20` (szew wschodni `E = 721675`). W południowo-wschodnim narożniku kafel przecina S8 (krótki odcinek 383,039 m w stronę Zambrowa — stąd `no_standalone_start: true` zgodnie z ADR 0231), wiadukt drogi `tertiary` nad S8 oraz trzy mosty przecięte południowym szwem `N = 576767` nad rzeką Dąb. Dane przygotowano w prywatnym stagingu z cache tylko do odczytu `F:\kamion-archiwum\cache-prep\s8-zambrow-21` po odpięciu junctionów `Data/raw/{derived,gugik,osm}` wyłącznie w worktree.

## Decyzja
1. **Kafel i układ współrzędnych:** komórka `(-28, -9)` siatki ADR 0203, EPSG:2180 `[719627, 576767, 721675, 578815]` (2048 × 2048 m), kotwica `(720651.0, 577791.0)`, `origin.z = 127.57 m` (PL-EVRF2007-NH, EPSG:9651). Powiat rdzenia: TERYT `2014` (otoczenie `far_field`: `2014` i `2007`). Flaga rejestru: `water.enabled: true` (ADR 0210).
2. **Źródła offline i izolacja:** 15 plików skopiowano z `F:\kamion-archiwum\cache-prep\s8-zambrow-21` do prywatnego `Data/raw/{gugik,osm}` (14 plików GUGiK `419,68 MiB` + OSM `74,32 MiB`), weryfikacja SHA-256 i rozmiarów względem `Data/SourceManifests/`: **15/15 OK**. `Data/raw/derived` jest prywatnym katalogiem worktree (w main brak `Data/raw/derived/s8-zambrow-21`). Pipeline uruchomiono z `--offline-index`:
   - OSM: `podlaskie-261108.osm.pbf` (`© OpenStreetMap contributors`, ODbL 1.0).
   - NMT 1 m PL-EVRF2007-NH: `N-34-105-D-c-3-1`, `N-34-105-D-c-3-2` (`akt_data 2025-05-01`, `blad_sr_wys 0.04 m`, seria `82687`), `N-34-105-D-c-3-3`, `N-34-105-D-c-3-4` (`akt_data 2025-04-26`, `blad_sr_wys 0.12 m`, seria `82241`). Brak `sources.authored.json` (nie było pinu roku NMT).
   - Orto RGB 0,25 m (`2024-05-27`, seria `81421`): te same cztery godła; wyłącznie referencja wyrównania i QA.
   - BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2014` (rdzeń + `far_field`) i `2007` (`far_field`).
3. **Trasa startowa (`route_endpoints.json` → `route_start.json`):** `no_standalone_start: true` (ADR 0231, tylko streaming). Trasa kontrolna od węzła `Bw183873238:1942878670-1942878648:0s` (`721675.0, 577043.327`) przez `n1942878648` (`721444.722, 576796.398`) do `Bw253656373:1942878648-1942878646:0e` (`721410.819, 576767.0`) — `192` punkty co `2 m`, `382,59 m` (`--check-route` OK, 3 węzły).

## Wyniki weryfikacji
- **Szew wschodni `s8-zambrow-20 / 21` (`E = 721675`):** `7` węzłów brzegowych w `roads.graph.json`. Obie jezdnie S8 zgodne z planem:
  - `tam` (`way 183873238`, wlot): `721675.000, 577043.327` (`dE = 0,000 m`, `dN = +0,000034 m`), kąt od normalnej `51,47°` (plan `51,47°`).
  - `powrot` (`way 253656379`, wylot): `721675.000, 577026.485` (`dE = 0,000 m`, `dN = -0,000446 m`), kąt od normalnej `51,94°` (plan `51,94°`).
  - Rozstaw osi na szwie: `16,842 m` (plan `16,842 m`).
- **Szew południowy `s8-zambrow-21 / 22` (`N = 576767`):** `5` węzłów brzegowych w `roads.graph.json`. Obie jezdnie S8 (na mostach!) zgodne z planem:
  - `tam` (`way 253656373`, wylot, `bridge=yes`): `721410.819, 576767.000` (`dE = -0,000432 m`, `dN = 0,000 m`), kąt od normalnej `49,07°` (plan `49,07°`).
  - `powrot` (`way 253656365`, wlot, `bridge=yes`): `721427.344, 576767.000` (`dE = +0,000259 m`, `dN = 0,000 m`), kąt od normalnej `49,60°` (plan `49,60°`).
  - Rozstaw osi na szwie: `16,525 m` (plan `16,524 m`).
  - Równolegle na szwie `N = 576767` przechodzi trzeci most: `way 253656392` (`tertiary`, `bridge=yes`, `layer=1`) na `E = 721446,805`.
- **Pozostałe krawędzie:** `1` węzeł brzegowy na północy (`N = 578815`, `way 97648433` `E = 720824,811`), `0` na zachodzie (`E = 719627`).
- **Graf dróg:** `49` węzłów, `51` krawędzi (`residential`: `4201,4 m`, `tertiary`: `1617,0 m`, `service`: `1245,6 m`, `motorway`: `742,409 m` — `tam` `383,039 m`, `powrot` `359,370 m`).
- **Teren i styk roczników NMT:** `2049 × 2049` próbek, `missing_samples = 0`, zakres `117,80–135,02 m` (śr. `128,005 m`). Styk `82687 (2025-05-01)` z `82241 (2025-04-26)` na `heightmap_2049.r16`:
  - zachód (`3-1/3-3`, `N = 577764`): mediana `|dz| = 0,0301 m`, `p95 = 0,1134 m`, `max = 0,2201 m` (kontrola 20 m N: `0,0301 / 0,1202 / 0,3502 m`);
  - wschód (`3-2/3-4`, `N = 577859`): mediana `|dz| = 0,0301 m`, `p95 = 0,1102 m`, `max = 0,4502 m` (kontrola 20 m N: `0,0298 / 0,1102 / 0,3400 m`).
  - Styk pionowy `E = 720000`: mediana `0,0298 m`, `p95 = 0,1400 m`, `max = 0,4098 m` (kontrola 20 m W: `0,0301 / 0,1500 / 0,4102 m`).
  - Orto: `8192 × 8192`, `missing_pixels = 0`.
- **Mosty (4 obiekty w `roads_qa.json`, wszystkie `confidence=low`, `nmt_nodes_replaced_under_decks = 909`, `piers = 8`):**
  - `c:w1354526616:2595557880-2012727865` (wiadukt `tertiary` `w190633586` nad S8): przęsło `86,3 m` (`bridge_m = 86,7 m`), `2` filary, szer. `6,1 m`, `max_grade = 0,035`.
  - `c:w183873238:1942878670-1942878648` (S8 `tam`, most `w253656373` na szwie S): przęsło `44,4 m` (`bridge_m = 44,9 m`), `1` filar, szer. `10,0 m`, `max_grade = 0,0144`.
  - `c:w253656365:1961405029-1942878650` (S8 `powrot`, most `w253656365` na szwie S): przęsło `34,0 m` (`bridge_m = 34,4 m`), `1` filar, szer. `9,5 m`, `max_grade = 0,0114`.
  - `c:w253656392:2595557871-1949607767` (most `tertiary` `w253656392` na szwie S): przęsło `16,5 m` (`bridge_m = 16,9 m`), `0` filarów, szer. `6,5 m`, `max_grade = 0,0342`.
- **Ograniczenia HGV, budowa, kolej:** na S8 (`4` krawędzie `motorway`): `lanes = 2`, `oneway = yes`, `maxspeed = 120`, `maxaxleload = 11.5`, `toll:hgv = yes` (OSM + override `s8-etoll-mainline-to-choroszcz-dp2287b`), `surface = asphalt`, `shoulder = right`. W rdzeniu brak `hgv=no`, `maxweight`, `maxheight`, `construction`, `proposed`, `railway` oraz brak innych `maxaxleload` niż `11.5` (2 trafienia `maxaxleload=10` w zgrubnym skanie WGS84 leżą poza granicą kafla). `turn_restrictions = 0`.
- **Woda (ADR 0210):** `6` zbiorników (`4` BDOT10k `OT_PTWP_A` + `2` OSM), `14` cieków (`1` BDOT10k `OT_SWRS_L` + `13` OSM, w tym rzeka Dąb meandrująca przy południowym szwie), `water_nodes = 10 783`, `bed_nodes = 7 871` (`bed_lowered_m_max = 1,95 m`), `water_sheet = 16 121 m²` / `8 694` tris.
- **Budowa świata (`build_world.py --region s8-zambrow-21 --context --refresh-restrictions`, `627,6 s`):**
  - `64` chunki GLB: `371,6 MiB` High / `113,3 MiB` Low; `far_field`: `44 609` tris (`2,97 MiB`) High / `4 880` tris (`0,25 MiB`) Low (łącznie `130` plików GLB, `488,19 MiB`).
  - `terrain walls > 0,15 m`: **2** (max **`0,687 m`**, `steep_grass:verge_grass` na prawym poboczu `c:w253656365:1961405029-1942878650:R:1`, `e = 1023,7..1023,9, n = -778,6..-778,4` — przy wschodnim szwie `E = 721675`).
  - `road consistency`: **6** poza trasą (`1 × lane_blind_end` na `w1444238290` przy `j:n13251998032`, `1 × marking_off_carriageway` `P-7b` + `3 × obstacle_in_lane` `none` na `w183873238`/`w253656373` przy `e = 1023,85..1023,97`, `1 × obstacle_in_lane` `none` na `w253656392`/`w253656427` przy `e = 1023,97`), **`0` na trasie**.
  - `road clearance`: `63 552` sprawdzonych, `violations_after = 0`.
  - `grade_over_limit = []`.
  - `mesh_budget.frame_estimate` (7 kamer): max High **`524 249` tris** (`route_s0064`), max Low **`192 289` tris** (`route_s0064`) — oba znacznie poniżej hipotez `docs/06 §6`.
  - KRTG v2: `s8-zambrow-21_route.bytes` (`5,5 KB`, `49` węzłów, `51` krawędzi, `4` oneway, `4` limit-tagged, `0` relacji OSM; niecommitowane przed importem/.meta zgodnie z ADR 0166).
- **Testy budżetowe GIS (`wgpy.cmd -m pytest`):** `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py` → **75 passed, 2 skipped** (`124,38 s`).
- **Kontrola wizualna danych wejściowych:** obejrzano `ortho_graph_overlay.jpg`, `ortho_se_bridges_zoom.jpg` i `heightmap_hillshade.jpg` — osie dróg, wiadukt `w190633586` i trzy mosty na szwie południowym pokrywają się z ortofoto GUGiK 2024; na hillshade brak schodków między seriami NMT `82687` i `82241`.

## Znalezione problemy / otwarte kwestie
1. **Brak dopasowania ID BDOT10k 2014 do LoD1 2024 / LoD2 2017:** ten sam problem powiatu `2014` co w `s8-zambrow-23` (ADR 1066) — **`0 / 209`** budynków w rdzeniu (`bdot10k_storeys = 193`, `default = 16`) oraz **`0 / 1513`** w `far_field` (`WORKING_VALUE-bdot-storeys-typology = 978`, `WORKING_VALUE-osm-storeys-typology = 535`) dostało wysokości LoD. Do naprawy osobnym zadaniem (fallback przestrzenny w `tools/worldgen/buildings.py`).
2. **Trzy mosty przecięte południowym szwem `N = 576767` (`s8-zambrow-21 / 22`):** obie jezdnie S8 (`w253656373`, `w253656365`, rzędne pomostu interpolowane z przyczółków, `confidence=low`) i most `tertiary` `w253656392` przechodzą przez szew nad rzeką Dąb. Wymaga jednoczesnego odbioru kafli `s8-zambrow-21` i `s8-zambrow-22` (brak podwójnych przyczółków, ciągłość pomostów, szerokości `10,0 m` vs `9,5 m` i ciągłość cieku).
3. **Skrajne artefakty na wschodnim szwie `E = 721675` (`s8-zambrow-20 / 21`):** `2` ściany terenu (`0,687 m` i `0,680 m` `steep_grass:verge_grass` na `w253656365` przy `e = 1023,7..1023,9`) oraz `5` przypadków `road_consistency` w odległości `0,03–0,15 m` od krawędzi kafla (`what: "none"` / `P-7b`). Do weryfikacji na połączonych kaflach `20 + 21` w playerze.
4. **Import Win64 / odbiór playera / visual-qa High clear i overcast:** oczekuje na uzgodnienie z liderem (`UNVERIFIED`).
5. **Nośność mostów i ograniczenia przy węzłach poza PBF:** pozostają `UNVERIFIED` zgodnie z planem `d67-etap8`.

## Odtworzenie
```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
& $wgpy tools/worldgen/build_region.py --region s8-zambrow-21 --offline-index
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-s8-zambrow-21-s25
try {
  & $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-21 --check-route
  & $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-21 --context --refresh-restrictions
  & $wgpy scripts/export-route.py --region s8-zambrow-21
  & $wgpy -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
} finally {
  pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner tile-s8-zambrow-21-s25
}
```
