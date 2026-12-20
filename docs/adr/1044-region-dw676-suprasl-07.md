# ADR 1044 — region `dw676-suprasl-07`: DW676 (Wygoda → Supraśl, odcinek 7)

Status: Proposed (agent `tile-dw676-suprasl-07-s25`, gałąź `tile-dw676-suprasl-07-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, plan `Data/Plans/d67-etap4/PLAN.md`.

## Kontekst
Kafel `dw676-suprasl-07` należy do etapu 4 planu Podlasia (`d67-etap4`, łańcuch DW676, zależność kolejki: `dw676-suprasl-06`). Przez kafel przebiega `2843,713 m` łącznej długości krawędzi drogi wojewódzkiej DW676 (`highway=secondary`, `ref=676`, `surface=asphalt`, 15 krawędzi grafu): odcinek dwukierunkowy `w642937709` (`1408,701 m`, `maxspeed=90`, `width=7,0 m` po clampie BDOT/PTB2022), odcinek dwujezdniowy przy wjeździe do Supraśla (`w61216987` `436,224 m` i `w705264365` `436,541 m`, oba `oneway=yes`, `lanes=1`, `maxspeed=50`, `width=5,75 m`) oraz ulica Białostocka `w345708642` (`562,247 m`, `oneway=no`, `lanes=2`, `maxspeed=50`, `width=7,0 m`). Pozostałą sieć tworzą `residential` (`11 224,41 m`), `service` (`2605,48 m`) i `living_street` (`108,29 m`); łącznie `152` węzły grafu, `184` krawędzie, `982` budynki.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(5,3)`, `EPSG:2180` bbox `[787211, 601343, 789259, 603391]` (2048 × 2048 m), kotwica `(788235, 602367)`, wysokość kotwicy z NMT `origin.z = 132,12 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`cmd /c rmdir`, dane main nienaruszone). Skopiowano `12/12` plików (`548 889 083 B`, `523,46 MiB`) z `F:\kamion-archiwum\cache-prep\dw676-suprasl-07` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatu `2002`) wraz z keszem OSM `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl`. Weryfikacja rozmiaru i SHA-256 względem `Data/SourceManifests/`: `ok=12/12, bad_cache=0, bad_dst=0, unchecked=[]` (`artifacts/tile-dw676-suprasl-07-s25/staging_sha256.json`). Brak `sources.authored.json` (brak pinu NMT); `ingest.py` zwrócił kod 1 z komunikatem `accepted offline index`, po czym uruchomiono `build_region.py --region dw676-suprasl-07 --offline-index` (ADR 0960, margines 32 m).
3. **Powiat:** `2002` (białostocki).
4. **Brak importu Win64 w tym kroku:** import Win64 oraz visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem. Wygenerowany plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/dw676-suprasl-07_route.bytes` (`14 605 B`) nie jest commitowany (zgodnie z ADR 0166 i zakresem oddania).
5. **Woda (do decyzji lidera):** rejestr `regions.py` nie ma flag `water` ani `rail`. Audyt PBF (+50 m) wykazał rzekę **Supraśl** (`way 542750326`, 17 514,92 m całości), `14` obszarów `natural=water` (w tym `water=river` ×2, `water=pond` ×1), `17` `ditch`, `2` `drain` i `4` przepusty (`tunnel=culvert`). W `streetscape_qa.json` (`mesh_budget.frame_estimate`) estymowana geometria wody w kadrze wynosi do `5168` tris (High; `0` na Low).

## Dane, styki NMT/ORTO i audyt OSM
- **NMT (`wave-offline-nmt-dw676-suprasl-07`, 2025-05-21, `PL-EVRF2007-NH`):** 4 arkusze `N-34-107-B-c-1-4`, `2-3`, `3-2`, `4-1`. Mozaika `2049×2049`, `missing_samples=0`, zakres `120,74–155,52 m` (śr. `137,006 m`), `sha256_r16=9ec061ed76b8a1af...`.
- **Zgodność roczników i SHA na szwach NMT i ORTO:**
  - `dw676-suprasl-06 ↔ 07`: wspólne NMT `N-34-107-B-c-3-2` (`db0f7f55af2a`), `N-34-107-B-c-4-1` (`0329ead1d566`), oba `2025-05-21`; wspólne ORTO `3-2` (`05f0ca053bb7`), `4-1` (`958da03a1c58`), oba `2024-05-26`. Identyczne SHA.
  - `dw676-suprasl-07 ↔ 08`: wspólne NMT `N-34-107-B-c-2-3` (`070c47027a39`), `N-34-107-B-c-4-1` (`0329ead1d566`), oba `2025-05-21`; wspólne ORTO `2-3` (`3bddc1e16eb7`, `2024-06-28`), `4-1` (`958da03a1c58`, `2024-05-26`). Identyczne SHA. Bezpośrednie porównanie kolumny `heightmap_2049.r16` z `dw676-suprasl-08` nie było możliwe (brak r16 dla `08` w `Data/raw/derived` repo głównego), ale identyczne arkusze i SHA gwarantują zgodność źródła.
- **ORTO (`wave-offline-orto-dw676-suprasl-07`, RGB 0,25 m, 2024):** mozaika `8192×8192`, `missing_pixels=0 / 67 108 864`, `EPSG:2180`, `sha256=ce546e9b5d976ea9...`.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń `[23.30196, 53.19846, 23.3344, 53.21793]` i bufor ±4200 m `[23.23553, 53.1585, 23.401, 53.25785]`.
- **Budynki:** `982` (`gugik_lod1_2024`: 881, `default`: 56, `bdot10k_storeys`: 45; wys. `2,07–12,91 m`). W `world`: `house`: 668, `shed`: 232, `office`: 66, `hall`: 11, `block`: 3, `roof`: 2; `docks`: 0. Dachy domów: `gable:lod2+multi`: 251, `gable:lod2`: 142, `hip:lod2`: 117, `gable:lod1+multi`: 42, `gable:lod1`: 41, `gable:lod2_ridge+multi`: 33, `flat`: 15, `hip:lod1`: 9, `mono:lod2`: 8, `gable:lod2_ridge`: 5, `hip:lod2_ridge`: 5. Weathering: `prl`: 367, `new`: 244, `old`: 44.
- **Mosty, kolej, budowy, ograniczenia HGV (`podlaskie-261108.osm.pbf`, bufor +50 m):**
  - `0` mostów/wiaduktów, `0` linii kolejowych, `0` dróg `construction`/`proposed`.
  - `2` relacje `type=restriction` (potwierdzone przez `--refresh-restrictions`): `19826924` (`no_u_turn`, `hgv_only=false`, `61216987→705264365` via `n6624906085`) oraz `19826925` (`no_u_turn`, `hgv_only=false`, `705264365→61216987` via `n412171905`).
  - Brak tagów `hgv=no`, `maxweight`, `maxheight`, `maxaxleload` na drogach i węzłach w buforze. Wykryto `4` odcinki `access=private` (`track`: 658427544, 658427545; `service`: 937105380, 1212046193) oraz `2` bramy (`n4043965696` `access=customers`, `n11228861673` `access=private`). Węzeł `3039326453` z `hgv.csv` planu (`hgv=no`, `PL:sign_B-5`, `maxgvweightrating:hgv=3.5`) leży poza tym kaflem (`781074.73, 597357.91`, rejon `dw676-suprasl-02`). Dopuszczalna masa/wysokość pozostają `UNVERIFIED`.
  - Słupki kilometrowe (`highway=milestone`, `ref=676`): km 18 (`2349145066`, GPS), km 19 (`2349145071`, GPS).
  - Punkt paliwowy HGV z planu (`way 658427542`, centroid `789099.24, 602493.77`, `fuel:HGV_diesel=yes`, `capacity=4`) obecny w grafie z pętlą wjazd/wyjazd (nazwa handlowa z OSM nie jest przenoszona do gry).

## Szwy planu i trasa dwukierunkowa
- `dw676-suprasl-06 → dw676-suprasl-07` (S, `y=601343`): plan `(787222.3321, 601343.0)` vs graf `Bw642937709:5656028650-412171905:0s` `(787222.337, 601343.0)`, `z_terrain=146,11 m`, Δ=`0,0049 m`.
- `dw676-suprasl-07 → dw676-suprasl-08` (E, `x=789259`): plan `(789259.0, 602589.9479)` vs graf `Bw345708642:1154981908-3699795038:0e` `(789259.0, 602589.929)`, `z_terrain=131,79 m`, Δ=`0,0189 m`.
- Przejazd DW676 osiągalny w obu kierunkach:
  - `06 → 08`: `2407,172 m`, `12` węzłów (jezdnia `61216987`).
  - `08 → 06`: `2407,489 m`, `12` węzłów (jezdnia `705264365`).
- **UWAGA (nawrót w `route_start.json`):** `export-route.py` wyeksportował `2613` pkt i **`5224,5 m`** zamiast `2407,172 m`. W `graph_nodes` znajduje się niepożądany nawrót na krawędzi `w642937709` (`Bw642937709:5656028650-412171905:0s → n412171905 → Bw642937709:5656028650-412171905:0s → n412171905 → ...`, `14` węzłów zamiast `12`, `+2817,4 m`), spowodowany przyciąganiem pośrednich punktów `via_epsg2180` z upstreamowego `route_endpoints.json`. `route_endpoints.json` nie był zmieniany; wymaga poprawki przed odbiorem playera.

## Wyniki `build_world`, QA i testy
- `build_world.py --region dw676-suprasl-07 --context --refresh-restrictions`: exit 0, `1236,1 s` (`1277,3 s` całkowity krok, cały przebieg z `--check-route` i `export-route.py`: `1288,1 s`; slot `heavy` 5/5 zajęty i zwolniony w `finally`).
- Chunki: `64` GLB — `520 MiB` High / `208 MiB` Low (`768 427 144 B` razem w `world/`).
- `far_field`: High `67 740` tris, Low `7696` tris; `1065` budynków (`office`: 649, `house`: 306, `hall`: 86, `block`: 24), `450` poligonów leśnych, `65` linii (`0` WN, `7` SN w pobliżu, `42` słupy SN, `2` maszty).
- `terrain_walls_qa.json`: `0` ścian > 0,15 m (`max_m: 0.0`).
- `road clearance`: `187 903` sprawdzonych, `101` przesuniętych, `5` obniżone, `43` przesunięte+obniżone, `15` usuniętych, `removed_final: 0`, `violations_after: 0`.
- `roads_qa.json`: `166` łańcuchów, `grade_over_limit: null`, `axis_smoothing_dev_max_m`: p50 `0,0`, p95 `0,71`, max `1,22`. DW676: `max_grade ≤ 0,0423` (limity `0,07`/`0,11`).
- `road_consistency_qa.json`: `4` przypadki (`lane_blind_end: 4`, wszystkie poza DW676: `j:n12118199133` ×2, `j:n1154995707`, `j:n1154970164`), **`on_route: {}`**.
- `KRTG v2`: `14 605 B` (`14,3 KB`), `152` węzły / `184` krawędzie (`oneway=16`), `2` relacje via-node (`0` unmapped), `2` SCC (główna `150/183`, poza zasięgiem `2/1`: `Sosnowa`).
- `verge flora` (ADR 0324): `8166` tris (`4` sekcje); `field crops` (ADR 0334 r3): `256` roślin `baulk_sward`, `8` chunków z kartami, `0` tris łanów głównych; `field bales`: `39` balotów sianokiszonki.
- **Estymacja klatki (`streetscape_qa.json`, `mesh_budget.frame_estimate`, przed cullingiem/batchingiem w Unity, nie pomiar playera; hipotezy `docs/06` §6: High ≤ 1,5–2 mln, Low ≤ 400–600 tys.):**
  - `route_s0327`: High `2 174 660` / Low `568 374` (72 mat.)
  - `route_s0980`: High `2 602 882` / Low `680 725` (90 mat.)
  - `route_s1633`: High `1 632 464` / Low `342 209` (22 mat.)
  - `route_s2286`: High `1 468 530` / Low `260 884` (18 mat.)
  - `route_s2939`: High `2 083 316` / Low `474 601` (62 mat.)
  - `route_s3592`: High **`2 742 101`** / Low **`740 999`** (90 mat.)
  - `route_s4245`: High `2 373 528` / Low `582 358` (90 mat.)
  - `route_s4898`: High `496 882` / Low `173 781` (70 mat.)
  - `edge-west`: High `1 310 202` / Low `242 546`; `edge-east`: High `411 203` / Low `116 226`; `edge-south`: High `762 373` / Low `161 705`; `edge-north`: High `151 175` / Low `44 337`.
- **Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`):** `75 passed, 2 skipped` w `75,72 s`.

## Przegląd geometrii z góry vs ortofoto (`junction_topview.py`, 7 JPG obejrzanych)
Dowody: `artifacts/tile-dw676-suprasl-07-s25/junctions/j1..j7.jpg`.
- `j1_seam_06_07`: DW676 wchodzi ciągle od S (`y=601343`, `x=787222.3`), 2 pasy + linia przerywana + pobocze SE zgodne z ortofoto. Brak wejścia w czwarty kafel.
- `j2_divided_west`: przejście z odcinka 2-pasowego w odcinek rozdzielony (`n412171905`) i czerwony ciąg rowerowy po stronie SE zgodne z orto; brak powierzchni wyłączonej (P-21) na rozgałęzieniu (szlif).
- `j3_divided_mid`: przejścia P-10 i skrzyżowania zgodne z orto; obie jednokierunkowe jezdnie (`61216987` / `705264365`) sklejone w jedną szeroką taśmę asfaltu bez wąskiej wysepki środkowej widocznej na orto (szlif).
- `j4_divided_east`: wschodni węzeł (`n6624906085`), przejścia P-10 i ulice boczne zgodne z orto; jak wyżej brak wysepki dzielącej.
- `j5_fuel_poi`: pętla wjazdu/wyjazdu punktu paliwowego HGV (`way 658427542`) i plac utwardzony zgodne z lokalizacją na orto; drobne niedokładności: linie stanowisk parkingowych wychodzą nieco poza realny plac na SE, ścieżka rowerowa bez zaznaczonego przejazdu przez oba wjazdy.
- `j6_seam_07_08`: ciągłe dojście DW676 i wydzielonego ciągu rowerowo-pieszego do szwu E (`x=789259, y=602589.9`), trójkąty P-13 na ulicy bocznej zgodne z orto.
- `j7_lane_blind_end`: `lane_blind_end` poza trasą (`j:n12118199133`) wynika z krótkiego sięgacza brukowego / krawężnika zgodnego z orto.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. **Nawrót w `route_start.json` (`5224,5 m` zamiast `2407,172 m`):** naprawić snapping punktów `via_epsg2180` w `export-route.py` lub skorygować `route_endpoints.json` (`Bw642937709:5656028650-412171905:0s → n412171905 → Bw642937709:5656028650-412171905:0s → n412171905`).
3. **Wysepka środkowa** na odcinku rozdzielonym (`w61216987` / `w705264365`) i klin P-21 na `j2_divided_west` — obecnie sklejony szeroki asfalt.
4. **Plac punktu paliwowego HGV `way 658427542`:** przyciąć `marking_yard` do realnego placu i oznaczyć przejazdy rowerowe.
5. **Estymacja trójkątów High (`route_s0980`, `route_s3592`, `route_s4245`: `2,37–2,74 mln`):** zmierzyć realnie na PC po imporcie Win64 (przed cullingiem/batchingiem przekracza hipotezę `1,5–2 mln`; Low `route_s3592` `741 tys.` przekracza hipotezę `400–600 tys.`).
6. Decyzja lidera ws. flagi `water=True` w `regions.py` dla rzeki Supraśl (`way 542750326`) i obszarów wodnych.
7. Pełne sprawdzenie szwów `qa/seams.py` dla par `05–06–07` i `07–08` po wygenerowaniu `dw676-suprasl-06` oraz skopiowaniu `derived` sąsiada `08`.
