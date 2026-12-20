# ADR 1050 — region `s8-zambrow-04` (S8 Jeżewo – Zambrów, odcinek 4, plan d67-etap8)

Status: Proposed (zadanie `tile-s8-zambrow-04-s25`, gałąź `tile-s8-zambrow-04-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0203 (siatka kafli), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin NMT / szew), ADR 0960 (luki NMT/PRG), plan `Data/Plans/d67-etap8/PLAN.md`, kolejka `queue.csv` (zależność: `s8-zambrow-03`).

## Kontekst
Kafel `s8-zambrow-04` należy do etapu 8 planu Podlasia (`d67-etap8`, łańcuch S8 Jeżewo – Zambrów). Przez kafel przebiegają obie jezdnie drogi ekspresowej S8 (`motorway`, `oneway=yes`, `maxspeed=120`, `maxaxleload=11.5`, `toll:hgv=yes`), wraz z węzłem drogowym (łącznice `motorway_link`, rondo na drodze `tertiary` pod wiaduktami, 3 wiadukty `bridge=viaduct` oraz 6 relacji `type=restriction`). Status regionu w rejestrze: `definition_only` do odbioru; brak flag `rail`/`water` w rejestrze.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(-17,-3)`, `EPSG:2180` bbox `[742155, 589055, 744203, 591103]` (2048 × 2048 m), kotwica `(743179.0, 590079.0)`, wysokość kotwicy z NMT `origin.z = 125.15 m` (`PL-EVRF2007-NH`). Powiat rdzenia: `2013` (zambrowski); powiaty `2002` i `2014` w otoczeniu `far_field` (±4200 m).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` (`cmd /c rmdir`, dane main nienaruszone). Skopiowano 18/18 plików z `F:\kamion-archiwum\cache-prep\s8-zambrow-04` (537,75 MiB GUGiK + 77,94 MB `podlaskie-261108.osm.pbf`) oraz kesz `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` (101,90 MB, tylko odczyt z main). Zweryfikowano SHA-256 i rozmiary 18/18 względem `Data/SourceManifests/` (`artifacts/tile-s8-zambrow-04-s25/staging_sha256.json`: `ok=18, bad=0`). Brak `sources.authored.json`; użyto `--offline-index`.
3. **Brak importu Win64 w tym kroku:** import Win64 i visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem — odbiór playera **oczekujący**. Wygenerowany plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-04_route.bytes` (9612 B) nie jest commitowany (ADR 0166).
4. **Bez zmian poza zakresem:** `ProjectSettings/`, `Packages/`, `.asmdef`, `.meta` i inne regiony nietknięte. `tools/worldgen/buildings.py` nie był modyfikowany (patrz obserwacja o UUID BDOT10k powiatu 2013 niżej).

## Dane, styki NMT/ORTO i audyt OSM
- **NMT (`wave-offline-nmt-s8-zambrow-04`, 2025-05-20, `PL-EVRF2007-NH`):** 4 arkusze `N-34-106-C-a-2-4` (`995b81009b57`), `C-a-4-2` (`58a66d4f339d`), `C-b-1-3` (`e73b4babd1a8`), `C-b-3-1` (`f65e9106debd`). Siatka `2049×2049`, `missing_samples=0`, zakres `113,18–141,38 m` (śr. `125,466 m`, `span_m=31.0`, `offset_m=112.0`, kwantyzacja `0,473 mm`, nachylenie p50 `1,91°`, p99 `22,91°`, rzędna trasy `124,50–132,73 m`).
- **Zgodność roczników i SHA na szwach NMT/ORTO:**
  - `s8-zambrow-03` ↔ `s8-zambrow-04` (E, `x=744203`): wspólne `N-34-106-C-b-1-3` i `C-b-3-1` — identyczne SHA i daty (NMT `2025-05-20`, ORTO `2024-05-27`).
  - `s8-zambrow-04` ↔ `s8-zambrow-05` (W, `x=742155`): wspólne `N-34-106-C-a-2-4` i `C-a-4-2` — identyczne SHA i daty (NMT `2025-05-20`, ORTO `2024-05-27`).
- **ORTO (`wave-offline-orto-s8-zambrow-04`, RGB 0,25 m, `2024-05-27`):** `8192×8192 px`, `missing_pixels=0 / 67 108 864`.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` obejmuje rdzeń kafla (`[22.61863, 53.11131, 22.65230, 53.12961]` z buforem +50 m).
- **Budynki (ważna obserwacja dla lidera):** **168** (`bdot10k`: 160, `osm`: 8; wys. `4,5–13,5 m`, p50 `4,5 m`). Źródła wysokości: `bdot10k_storeys`: **160**, `osm_levels`: 1, `default`: 7 — **0 dopasowań LoD1 2024 i LoD2 2017** w rdzeniu. Sprawdzenie zawartości `2013_lod1_2024.zip` (`2013_N-34-106-c-b-1-3.gml`) wykazało obecność `<bldg:Building>` ze starym `buildingId` BDOT10k (`wersjaId=2022-10-27`, np. `2ED37452-...`), podczas gdy `2013_GPKG.zip` (`BDOT10k 2024`) używa nowych UUID v1 (np. `97f63f52-3578-11ef-...`). W `far_field` (powiaty otoczenia) `gugik-lod1-measuredHeight` dopasował 135/1097 budynków.
- **Mosty / wiadukty w grafie (3 obiekty `bridge=viaduct`, `layer=1`):**
  - `519307030` (`motorway_link`, 17,25 m, 1 pas, `oneway=yes`; w `roads_qa.json` jako łańcuch `c:w362620656`, `span_m=16.9`)
  - `519307032` (`motorway` tam, 20,46 m, 2 pasy, `oneway=yes`; `c:w519307032`, `span_m=20.0`)
  - `519307034` (`motorway` powrót, 21,39 m, 2 pasy, `oneway=yes`; `c:w1295381782`, `span_m=21.0`, `walled_ramps`: `walled_m=14.0`, `max_wall_h_m=6.61 m`)
  - Wszystkie 3 mają `confidence=low` (wysokość pomostu interpolowana między przyczółkami, 0 podpór, 199 węzłów NMT podmienionych pod pomostami).
- **HGV, budowy, woda, kolej, restrykcje (`podlaskie-261108.osm.pbf`, bufor +50 m):**
  - S8: `maxaxleload=11.5`, `toll:hgv=yes`, `maxspeed=120`, `lanes=2` (oraz odcinki 3-pasowe: `1295381783`, `1295381781`, `561329716`). Brak `hgv=no`, `maxweight`, `maxheight`, `hazmat`. Nośność rzeczywista obiektów i ograniczenia przy węzłach pozostają `UNVERIFIED`.
  - `highway=construction`/`proposed`: **0**.
  - Kolej (`railway=*`): **0** w warstwach PKL (zgodnie z brakiem flagi `rail`). Brak flagi `water` w rejestrze.
  - **6 relacji `type=restriction`** zapisanych przez `--refresh-restrictions` do `turn_restrictions.json`: `12093901` (`no_left_turn`, `362620664`→`n5064018516`→`362620665`), `12093902` (`no_left_turn`, `545540954`→`n1900410844`→`688393120`), `12093903` (`only_straight_on`, `688393122`→`n6455114996`→`102591126`), `12093904` (`only_straight_on`, `688393125`→`n6455115000`→`491409915`), `12093905` (`only_straight_on`, `688393127`→`n6455115002`→`362620662`), `12093906` (`no_u_turn`, `519307031`→`w888490237`→`362620653`). W `KRTG v3`: 4 `via-node`, 1 `via-way`, 1 `unmapped` (`362620664` poza grafem kafla).

## Szwy planu i trasa dwukierunkowa
- `s8-zambrow-03 → s8-zambrow-04` (E, `x=744203`):
  - `tam`: plan `(744203.000000, 590160.905330)` vs graf `Bw519307022:5063992242-5412807803:0s` `(744203.000, 590160.905)`, `z_terrain=124.50 m`, Δ=`0.0003 m`.
  - `powrót`: plan `(744203.000000, 590140.548220)` vs graf `Bw743442345:5186992502-5063992239:0e` `(744203.000, 590140.548)`, `z_terrain=124.57 m`, Δ=`0.0002 m`.
- `s8-zambrow-04 → s8-zambrow-05` (W, `x=742155`):
  - `tam`: plan `(742155.000000, 589601.113006)` vs graf `Bw1295381781:2709164001-12003519558:0e` `(742155.000, 589601.113)`, `z_terrain=132.43 m`, Δ=`0.0000 m`.
  - `powrót`: plan `(742155.000000, 589582.494629)` vs graf `Bw561329712:2709163997-3668924616:0s` `(742155.000, 589582.495)`, `z_terrain=132.40 m`, Δ=`0.0004 m`.
- **Ciągłość obu jezdni S8 (respektując `oneway=yes`):**
  - `tam` (`03 → 05`): **7 krawędzi / 8 węzłów**, `2133.08 m` (Δ `0.000 m` vs `przejazd.csv`: `8017.741 - 5884.661 = 2133.080 m`).
  - `powrót` (`05 → 03`): **6 krawędzi / 7 węzłów**, `2132.717 m` (Δ `0.001 m` vs `przejazd.csv`: `30258.606 - 28125.888 = 2132.718 m`).
- `build_world --check-route`: `s8-zambrow-04: trasa OK (8 węzłów)`. `export-route.py`: `1067 pkt`, `2133 m` (`route_start.json`: `2132.95 m`).

## Wyniki `build_world`, QA i testy
- Slot `heavy` zajęty i zwolniony w `finally`: `build_world` `[world 689.3s] done` w `build_world.log` (eksport GLB `533.0 s`, ekstrakcja `far_field` `115.9 s`), `export-route` exit 0, `qa_report` exit 0.
- Graf: `71` węzłów, `74` krawędzie (`15 891.51 m`: `tertiary` 4589.27 m, `motorway` 4265.80 m, `unclassified` 2429.85 m, `service` 2253.40 m, `residential` 1481.33 m, `motorway_link` 871.86 m).
- Świat: **64 chunki GLB (`404 MiB` High / `139 MiB` Low)**, `270` instancji w `world_manifest.json`, `622.2 MiB` w prywatnym `Data/raw/derived/s8-zambrow-04/`.
- `far_field`: High `48 209` tris / Low `5 082` tris (`1097` budynków: `office: 659, hall: 364, house: 72, block: 2`; `392` poligony leśne; `89` linii, `1` WN BDOT, `9` SN, `8` słupów WN, `2` maszty).
- `roads_qa.json`: `56` łańcuchów, `26` skrzyżowań, `grade_over_limit: []`, `axis_smoothing_deviation_m` p50 `0.0` / p95 `0.213` / max `4.376 m` (z `fork_shifts` na łącznicach), `gore_p21`: `3` strefy (`130.4 m²`), `crossings_snapped: 6`.
- `road clearance`: `32 462` sprawdzonych, `38` przesuniętych, `17` przesuniętych+obniżonych, `3` usunięte, `violations_after: 0`.
- `terrain_walls_qa.json`: `4` przypadki > 0,15 m, max `0.5 m` (wszystkie na skarpie trawiastej `verge_grass` przy szwie W `c:w561329712:2709163997-3668924616:L`, `e=-1020, n=-490`).
- `road_consistency_qa.json`: `5` przypadków (`lane_blind_end: 3`, `obstacle_in_lane: 2`), **`0` na trasie (`on_route: {}`)**.
- `KRTG v3`: `9.4 KB` (`9612 B`), `71` węzłów / `74` krawędzie (`oneway: 36`), 21 SCC (główna 46/51).
- Budżet klatki (estymacja generatora `streetscape_qa.json`, `mesh_budget.frame_estimate`, wobec hipotez `docs/06` §6):
  - Najcięższa kamera: `route_s0152` — High **`1 217 466`** tris (≤ 1,5–2,0 mln), Low **`431 208`** tris (≤ 400–600 tys.), 64 mat.
  - Pozostałe kamery trasy: High `299 533`–`1 033 884` tris, Low `91 598`–`392 927` tris.
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **`75 passed, 2 skipped` w `95.36 s`** (2 skipped: zależne od `Data/raw/derived/bialystok-industrial-c/world`, nieobecnego w izolowanym `derived`).

## Przegląd wizualny (GLB topview vs ortofoto — bez Unity)
Obejrzano 6 par `artifacts/tile-s8-zambrow-04-s25/topview/*.jpg` oraz `docs/reports/map/s8-zambrow-04_{hillshade_roads,ortho_alignment}.png`:
- `viaducts_s8_519307032_034.jpg`: wiadukty S8, łącznica, klin wyłączenia P-21, rondo z 4 przejściami zgodne z ortofoto 2024.
- `interchange_e_merge.jpg`: przejście 2→3 pasy na jezdni `tam` zgodne z ortofoto.
- `interchange_w_merge.jpg` i `seam_w_s8-zambrow-05.jpg`: klin P-21 na jezdni `tam` zgodny; na jezdni `powrót` (`561329716`) OSM podaje 3 pasy (do sprawdzenia przy odbiorze szwu z `s8-zambrow-05`).
- `seam_e_s8-zambrow-03.jpg`: obie jezdnie S8 2-pasowe dochodzą czysto do krawędzi `x=744203`; na północnej drodze serwisowej widać zmianę asfalt→żwir przy zmianie tagu OSM.
- **Odbiór playera (Win64 import + visual-qa High `clear` i `overcast`) oczekuje na uzgodnienie z liderem.**

## Otwarte do decyzji lidera
1. Import Win64 i visual-qa High (`clear` + `overcast`), zwłaszcza przejazd pod wiaduktami, `walled_ramps` (`max_wall_h_m=6.61 m` na `c:w1295381782`) i oba szwy (`03↔04↔05`).
2. Powiat `2013`: rozjazd UUID `buildingId` między `2013_lod1_2024.zip` (`wersjaId=2022-10-27`) a `2013_GPKG.zip` (`BDOT10k 2024`) powoduje 0 dopasowań LoD1/LoD2 w rdzeniu (160 budynków na `bdot10k_storeys`).
3. Weryfikacja 3-pasowej jezdni `561329716` na szwie W z `s8-zambrow-05` oraz `terrain_walls` max `0.5 m` na skarpie `c:w561329712`.
4. Pełny raport szwów `qa/seams.py` po zbudowaniu sąsiadów `s8-zambrow-03` i `s8-zambrow-05`.
5. Decyzja ws. nieprzeniesionej do KRTG relacji `12093901` (`from_way=362620664` poza grafem kafla).

## Odtworzenie
```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ingest.py --region s8-zambrow-04
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/build_region.py --region s8-zambrow-04 --offline-index
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region s8-zambrow-04 --check-route
pwsh -NoProfile -File artifacts/tile-s8-zambrow-04-s25/run_build_world.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/junction_topview.py --region s8-zambrow-04 --out artifacts/tile-s8-zambrow-04-s25/topview
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
