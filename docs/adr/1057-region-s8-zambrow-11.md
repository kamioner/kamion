# ADR 1057 — region `s8-zambrow-11`: S8 Jeżewo – Zambrów, odcinek 11

Status: Proposed (agent `tile-s8-zambrow-11-s25`, gałąź `tile-s8-zambrow-11-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, plan `Data/Plans/d67-etap8/PLAN.md`.

## Kontekst
Kafel `s8-zambrow-11` należy do etapu 8 planu Podlasia (`d67-etap8`, łańcuch S8 Jeżewo – Zambrów, zależność kolejki: `s8-zambrow-10`). Przez kafel przebiega dwujezdniowy odcinek drogi ekspresowej **S8** (`highway=motorway`, `ref=S8`, `oneway=yes`, `maxspeed=120 km/h`, `maxaxleload=11.5`, `toll:hgv=yes`), przecinający się z lokalną siecią dróg (w tym DW679, `secondary`). Graf kafla: **96 węzłów, 105 krawędzi** (`19 085,48 m` dróg ogółem, w tym `motorway` 4822,62 m / 19 odc., `motorway_link` 122,95 m / 1 odc., `tertiary` 5121,10 m / 21 odc., `residential` 2731,39 m / 13 odc., `unclassified` 2681,47 m / 10 odc., `secondary` 2472,05 m / 29 odc., `service` 1133,91 m / 12 odc.) oraz **282 budynki**.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(-22,-5)`, `EPSG:2180` bbox `[731915, 584959, 733963, 587007]` (2048 × 2048 m), kotwica `(732939.0, 585983.0)`, wysokość kotwicy z NMT `origin.z = 137,41 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`cmd /c rmdir`, katalogi main nienaruszone) i utworzono prywatne katalogi. Skopiowano **15/15** plików z `F:\kamion-archiwum\cache-prep\s8-zambrow-11` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2013` i `2014`) ze sprawdzeniem rozmiaru i SHA-256 względem `Data/SourceManifests/` (`artifacts/tile-s8-zambrow-11-s25/staging_sha256.json`: `ok=15, bad=0`). Brak `sources.authored.json` (bez pina roku NMT). `ingest.py` celowo odrzuca zaakceptowany indeks offline i wskazuje `build_region.py --region s8-zambrow-11 --offline-index` (ADR 0960, margines 32 m).
3. **Powiaty:** rdzeń w powiecie `2014` (zambrowski); powiat `2013` używany wyłącznie dla otoczenia `far_field` (±4200 m).
4. **Brak flag `rail`/`water`:** audyt OSM potwierdził **0** linii kolejowych i **0** rzek/strumieni/kanałów (49 cieków to `ditch`: 47 i `drain`: 2; 18 przepustów). Nie modyfikowano `tools/worldgen/regions.py`.
5. **Wykryty problem danych powiatu `2014` (nie naprawiano poza zakresem zadania):** w `buildings.geojson` uzyskano `bdot10k_storeys: 247`, `default: 35`, **`gugik_lod1_2024: 0`**, **`gugik_lod2_2017: 0`**. Przyczyna potwierdzona w cache `citygml_lod1_5587cff6da48bb49.pkl` (239 budynków) i `citygml_lod2_80c565ca915a1163.pkl` (213 budynków): BDOT10k 2024 ma nowe UUID `31aec99f-357c-11ef-...` (249 budynków), a LoD1 2024 / LoD2 2017 zachowują starsze UUID `1E5F931E-...` — nakładanie identyfikatorów w `tools/worldgen/buildings.py` daje **0** trafień (także bez uwzględnienia wielkości liter). Rekomendacja dla lidera: rozważyć dopasowanie przestrzenne fallback dla powiatu `2014` na całej fali `s8-zambrow`.
6. **Brak importu Win64 w tym kroku:** import Win64 oraz visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem. Wygenerowany plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-11_route.bytes` (`13 589 B`, `13.3 KB`) nie jest commitowany (ADR 0166 i zakres oddania).

## Dane, styki NMT/ORTO i audyt OSM
- **NMT (`wave-offline-nmt-s8-zambrow-11`, 2025-05-01, `PL-EVRF2007-NH`, 1 m):** 4 arkusze `N-34-105-D-b-4-3/4`, `N-34-105-D-d-2-1/2`. `2049×2049`, `missing_samples=0`, zakres `111,92–156,49 m` (śr. `129,607 m`), `sha256_r16: 83520fe2a8152292...`.
- **Zgodność roczników i SHA na szwach NMT:**
  - `s8-zambrow-10 ↔ s8-zambrow-11` (E, `x=733963`): wspólne `N-34-105-D-b-4-4` (`d9512421f7af...`), `N-34-105-D-d-2-2` (`049f7a2b8062...`) — identyczne SHA i data `2025-05-01`.
  - `s8-zambrow-11 ↔ s8-zambrow-12` (W, `x=731915`): wspólne `N-34-105-D-b-4-3` (`05ef6f86c23e...`), `N-34-105-D-d-2-1` (`19e731fc3db0...`) — identyczne SHA i data `2025-05-01`.
- **ORTO (`wave-offline-orto-s8-zambrow-11`, RGB 0,25 m, wszystkie 4 arkusze `2024-05-27`):** `8192×8192`, `missing_pixels=0 / 67 108 864`, `EPSG:2180`, `sha256: ea4e74be50a53a0c...`. Identyczne SHA i data z obydwoma sąsiadami (`s8-zambrow-10`: `b-4-4`, `d-2-2`; `s8-zambrow-12`: `b-4-3`, `d-2-1`). Brak mieszanych roczników.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń `[22.46372, 53.07863, 22.49573, 53.0979]` i bufor ±4200 m `[22.39814, 53.03908, 22.56147, 53.13741]`.
- **Mosty i wiadukty (`podlaskie-261108.osm.pbf`, bufor +50 m):**
  - W rdzeniu **6** obiektów mostowych na S8 (`layer=1`, `maxaxleload=11.5`):
    - `461135550` (`viaduct`, powrót, `37,22 m`; wygenerowany pomost `36,5 m`, 1 podpora)
    - `461135559` (`viaduct`, tam, `36,93 m`; wygenerowany pomost `36,5 m`, 1 podpora)
    - `743438928` (`bridge=yes`, powrót, `99,36 m`; wygenerowany pomost `99,0 m`, 3 podpory)
    - `743438930` (`bridge=yes`, tam, `84,69 m`; wygenerowany pomost `84,0 m`, 2 podpory)
    - `743438934` (`bridge=yes`, powrót, `19,08 m`; wygenerowany pomost `18,5 m`, 0 podpór)
    - `743438936` (`bridge=yes`, tam, `18,18 m`; wygenerowany pomost `17,5 m`, 0 podpór)
  - Dodatkowo w buforze +50 m poza rdzeniem (`length_core_m=0.0`): `296987202` (`50,13 m`) i `630342477` (`48,09 m`).
  - `hero bridges`: brak (`applied: [], stale: []`).
- **Kolej, budowy, woda, słupki:** `0` kolei, `0` odcinków `construction`/`proposed`, `49` cieków (`ditch`: 47, `drain`: 2, `river/stream/canal`: 0, `culvert`: 18), `7` słupków kilometrowych (`S8n` km 13 i 14; `ref=679` km 31–33; dawna DK8 km 599–600).
- **Ograniczenia HGV i relacje zakrętów:** `27` dróg w buforze +50 m z tagami ciężarowymi (`21`: `maxaxleload=11.5` + `toll:hgv=yes`; `6`: `maxaxleload=11.5`; w grafie rdzenia `30` krawędzi z tagami limitów). **0** zakazów `hgv=no`, `goods`, `maxweight`, `maxheight`, `maxwidth`, `maxlength`, `access`; **0** otagowanych węzłów. Brak tagów nie oznacza braku rzeczywistych zakazów — nośność i ograniczenia lokalne pozostają `UNVERIFIED`. `4` relacje `type=restriction` (`only_straight_on`, `hgv_only: false`: `2966419`, `12093898`, `12093899`, `12093900`; w KRTG: `via-node: 2`, `unmapped: 2`).

## Szwy planu i przejazd dwukierunkowy
| Szew / kierunek | Plan EPSG:2180 | Węzeł grafu | `z_terrain` | Δ | `way_id` / pasy / kąt |
|---|---|---|---|---|---|
| `10 → 11` (tam, W) | `733963.000000, 586537.793553` | `Bw630342475:5952348500-2709163976:0s` | `132,17 m` | `0,0004 m` | `630342475`, `3` pasy, `45,47°` |
| `10 → 11` (powrót, E) | `733963.000000, 586510.848175` | `Bw461135555:2709163890-2916233920:0e` | `131,84 m` | `0,0002 m` | `461135555`, `2` pasy, `45,67°` |
| `11 → 12` (tam, W) | `731915.000000, 585476.176171` | `Bw461135564:6958745262-6958745284:0e` | `147,28 m` | `0,0002 m` | `461135564`, `2` pasy, `2,98°` |
| `11 → 12` (powrót, E) | `731915.000000, 585457.374195` | `Bw543208459:2916233794-6958745261:0s` | `147,27 m` | `0,0002 m` | `543208459`, `2` pasy, `2,65°` |

- Rozstaw osi na szwie E: `26,9454 m` (plan: `26,945 m`); na szwie W: `18,8020 m` (plan: `18,802 m`).
- Punkt `via_epsg2180` (`732932.188498, 585653.590008`): węzeł `n6958745251`, `z_terrain=137,02 m`, Δ=`0,0005 m`.
- Osiągalność jednokierunkowa (z poszanowaniem `oneway=yes`):
  - **tam (`10→12`)**: osiągalna, **10 krawędzi**, **2413,347 m** (`tam_rev_check`: `false`).
  - **powrót (`12→10`)**: osiągalna, **9 krawędzi**, **2409,271 m** (`powrot_rev_check`: `false`).
- `build_world --check-route`: `s8-zambrow-11: trasa OK (11 węzłów)`. `export-route.py`: `1206` pkt, `2411,5 m`, `maxspeed_kmh: 120.0`.

## Wyniki `build_world`, QA i testy
- `build_region.py --region s8-zambrow-11 --offline-index`: exit 0, `1m52s`.
- `build_world.py --region s8-zambrow-11 --context --refresh-restrictions`: exit 0, `1057,8 s` (całość ze sprawdzeniem trasy i eksportem `1075 s`; slot `heavy` zajęty i zwolniony w `finally`).
- Chunki: `64` GLB High (**425,00 MiB**) / `64` GLB Low (**144,78 MiB**), **43 576** instancji.
- Budynki w `world`: `shed: 150, house: 93, office: 33, hall: 6, docks: 0` (razem 282).
- `far_field`: High `51 953` tris (`3 644 548 B`), Low `5 957` tris (`326 452 B`); `1084` budynków (`office: 702, hall: 356, house: 22, block: 4`), `582` poligony leśne, `84` linie (`1` HV BDOT), `43` słupy WN (`23` mapowane, `20` reguła, `0` nieokablowanych), `7` linii SN w pobliżu, `4` maszty.
- `terrain_walls_qa.json`: **0** ścian > 0,15 m (`max_m: 0.0`).
- `road_consistency_qa.json`: `5` przypadków (`lane_blind_end: 4`, `marking_off_carriageway: 1` na krawędzi `e=1023.99` — `P-7b`), **`0` na trasie**.
- `road clearance`: `34 099` sprawdzonych, `163` przesunięte, `1` obniżony, `65` przesunięte+obniżone, `21` usuniętych w trakcie, `removed_final: 0`, `violations_after: 0`.
- `roads_qa.json`: `74` łańcuchy, `36` skrzyżowań, `grade_over_limit: []`, `axis_smoothing_deviation_m` max `4,388 m` (p50 `0,0`, p95 `0,211`).
- `field_crops`: `221 988` tris (24 chunki z kartami); `verge_flora`: `16 888` tris; brak klucza `water` i `banks` w `world_manifest.json`.
- `KRTG v2`: `13,3 KB` (`13 589 B`), `96` węzłów / `105` krawędzi (`oneway: 46`, `skipped: 0`), `33` SCC (główna `63/72`, poza zasięgiem `26/25`).
- Budżet klatki (estymacja generatora `streetscape_qa.json`, `mesh_budget.frame_estimate`):
  - `route_s0151`: High `1 234 794` / Low `468 524` tris (71 mat.)
  - `route_s0453`: High `1 098 414` / Low `414 318` tris (69 mat.)
  - `route_s0754`: High `1 262 024` / Low `457 357` tris (66 mat.)
  - `route_s1056`: High `954 116` / Low `370 974` tris (66 mat.)
  - `route_s1358`: High `765 775` / Low `301 269` tris (61 mat.)
  - `route_s1659`: High `802 072` / Low `279 995` tris (59 mat.)
  - `route_s1961`: High `556 909` / Low `155 299` tris (37 mat.)
  - `route_s2263`: High `664 308` / Low `109 192` tris (15 mat.)
  - `roundabout_01..06_above`: High `904 462 – 1 073 965` / Low `339 731 – 387 987` tris (71 mat.)
  - `edge-west/east/south/north`: High `148 500 – 722 491` / Low `43 714 – 110 637` tris (9–32 mat.)
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **75 passed, 2 skipped** w `124,72 s`.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`, w tym obejrzenie 6 mostów/wiaduktów S8 i wschodniego szwu 45° z `s8-zambrow-10`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. Dopasowanie wysokości LoD1 2024 / LoD2 2017 w powiecie `2014`: rozjazd UUID między BDOT10k 2024 (`31aec99f-...`) a CityGML (`1E5F931E-...`) daje `0` trafień; obecnie wszystkie 282 budynki używają `bdot10k_storeys` (247) lub `default` (35).
3. `axis_smoothing_deviation_m.max = 4,388 m` (p95 `0,211 m`) — zweryfikować przy odbiorze wizualnym na zakręcie/rozwidleniu S8 (45° na wschodnim szwie i `fork_shifts` przy `n2709163890`).
4. `road_consistency_qa.json`: `marking_off_carriageway` (`P-7b`) na samej krawędzi wschodniej (`e=1023,99`) oraz 4× `lane_blind_end` na drogach bocznych (`on_route: false`).
5. Rzeczywiste nośności 6 obiektów mostowych S8 i ograniczenia HGV przy węzłach pozostają `UNVERIFIED`.
6. W `s8-zambrow-11` nie ma `sources.authored.json` (zbyteczny — identyczne SHA i roczniki NMT 2025-05-01 oraz ORTO 2024-05-27 na obu szwach).
