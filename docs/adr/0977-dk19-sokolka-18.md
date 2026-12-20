# ADR 0977 — kafel `dk19-sokolka-18`: DK19 Wasilków – Sokółka, odcinek 18 (plan `d67-etap9`)

Status: Proposed (do odbioru lidera; odbiór playera Win64 / visual-qa oczekujący), 2026-12-20. Gałąź `tile-dk19-sokolka-18-s25`.
Powiązane: ADR 0203 (siatka 2048 m), ADR 0166 (region inny niż C), ADR 0209 (pin rocznika NMT), ADR 0210 (woda opcjonalna), ADR 0231 (próg samodzielnego startu 450 m), ADR 0960 (luki NMT i PRG), plan `Data/Plans/d67-etap9/PLAN.md`.

## Kontekst
Kafel `dk19-sokolka-18` (komórka `(8, 13)` siatki ADR 0203) zamyka narożny łącznik DK19 między `dk19-sokolka-17` (szew S) i `dk19-sokolka-19` (szew E). Z uwagi na długość odcinka trasy (199,715 m < 450 m z ADR 0231) `route_endpoints.json` utrzymuje flagę `no_standalone_start: true`.

## Decyzja i zakres
1. **Parametry kafla**: EPSG:2180 `[793355, 621823, 795403, 623871]`, kotwica `(794379, 622847)`, `origin.z = 163,97 m` PL-EVRF2007-NH (EPSG:9651), powiat `2011` (100 %). Flagi rejestru: `water=False`, `rail=False`.
2. **Źródła offline (prywatny staging)**: 12/12 plików z `F:\kamion-archiwum\cache-prep\dk19-sokolka-18` (OSM `podlaskie-261108.osm.pbf`, 4× NMT 1 m 2025, 4× orto RGB 0,25 m 2024, BDOT10k/LoD1-2024/LoD2-2017 powiatu `2011`) skopiowanych po odpięciu junctionów `Data/raw/{derived,gugik,osm}` (`PRIVATE_DIR`), SHA-256 i rozmiary zgodne z `Data/SourceManifests` przed i po kopii. Zachowano `sources.authored.json` (`nmt_year: "2025"`) i `route_endpoints.json` (`no_standalone_start: true`).
3. **Styk roczników/dat NMT**: 4 arkusze z 2025 r. mają dwie daty aktualizacji — `N-34-95-D-d-1-2` / `1-4` (`2025-05-21`, `dt_pzgik=2025-11-12`) i `N-34-95-D-d-2-1` / `2-3` (`2025-08-09`, `dt_pzgik=2025-12-20`). Arkusze nie mają wspólnych węzłów nakładki (`gap_x = 1,0 m`, `gap_y = 1,0 m`). Na pionowym szwie `x = 794754,0` (`col=1399`) w `heightmap_2049.r16`: średni skok `|Δz| = 0,0657 m`, `p95 = 0,1898 m`, `max = 0,6201 m` (kolumny kontrolne obok: `0,0655 / 0,1898 m` i `0,0609 / 0,1702 m`), średnia ze znakiem `E-W = -0,0068 m` (brak przesunięcia systematycznego). Cały odcinek DK19 (`x ∈ [795260,2; 795403,0]`) leży w pojedynczym arkuszu `N-34-95-D-d-2-3` (`2025-08-09`).
4. **Zakres OSM**: kafel WGS84 `[23.41261, 53.37868, 23.44523, 53.39818]` oraz pierścień far_field ±4200 m `[23.34580, 53.33867, 23.51221, 53.43815]` w całości mieszczą się w `osm_extract.BBOX_WGS84 = (22.19, 52.96, 23.65, 53.66)`.

## Dane, graf i szwy (zmierzone)
- **NMT i orto**: NMT 2049×2049 `missing_samples=0` (min `143,95`, śr. `156,887`, max `179,70 m` EVRF2007-NH, krok kwantyzacji `0,5951 mm`, margines 32 m sprawdzony przez `--offline-index`). Orto 8192×8192 @ 0,25 m `missing_pixels=0 / 67 108 864`.
- **Graf dróg**: 45 węzłów, 45 krawędzi (9,96 km: `tertiary` 4616,9 m / 19 kraw., `unclassified` 3669,9 m / 15, `service` 1469,1 m / 10, `trunk` 199,7 m / 1); 9 węzłów brzegowych; 3 składowe silnie spójne (główna 41 węzłów / 43 kraw.; dwa narożne wycinki po 2 węzły: DK19 i `w469165025`).
- **DK19 (`w1266568393:391943982-11764306193`)**: `highway=trunk`, `ref=19`, `lanes=2`, `width=7,0 m` (= BDOT10k `7,0 m`, `dist_m=0,05 m`), `surface=asphalt`, `maxspeed=90`, `oneway=no`, **`maxaxleload=11.5`** (brak tagów `hgv`, `maxweight`, `maxheight` na całym grafie). Długość `199,715 m` w obu kierunkach (`tam` S→E i `powrot` E→S: OK, 2 węzły / 1 krawędź; `build_world.py --check-route`: OK).
- **Szwy względem planu `d67-etap9`**:
  - S (`dk19-sokolka-17 → dk19-sokolka-18`): węzeł `Bw1266568393:391943982-11764306193:0s`, `(795260.160, 621823.000)`, delta `0,000397 m`, `z = 152,49 m`.
  - E (`dk19-sokolka-18 → dk19-sokolka-19`): węzeł `Bw1266568393:391943982-11764306193:0e`, `(795403.000, 621962.580)`, delta `0,000201 m`, `z = 151,66 m`.
- **Relacje ograniczeń skrętu**: 1 relacja `turn_restrictions.json` (`17392007`, `only_straight_on`, `from_way=1266568394`, `to_way=1266568393`, `via_node=11764306193`) — `from_way` leży poza kaflem od strony `dk19-sokolka-19` (`in_graph=(False, True)`).
- **Budynki**: 244 (BDOT10k 225, OSM 19); źródła wysokości: `gugik_lod1_2024: 187`, `bdot10k_storeys: 38`, `default: 19`; wys. min `2,41`, med. `4,94`, max `10,45 m`.
- **Audyt PBF (+100 m) — obiekty poza trasą DK19**:
  - `construction`: **0**. `proposed`: **9** odcinków (w tym planowana `S19`: `w780246234`, `w780246235`, `w780246268` w kaflu; `w780246234` przecina w planach DK19 w narożniku SE — nie wchodzi do grafu).
  - Mosty: **1** poza DK19 (`tertiary` `w34168061`, `bridge=yes`, `14,5 m` w OSM / `14,0 m` przęsło w `roads_qa`, `624,86 m` od DK19, nad rzeką Sokołda). Na DK19: 0 mostów i 0 tuneli.
  - Kolej (`rail=False` w rejestrze): linia `w28817678` i bocznice/peron `w324215003` (`400–1347 m` od DK19) + 2 węzły `level_crossing` (`3101741064`, `13668897190`, `ref=006 213 123`, `421–464 m` od DK19). **0 przecięć z DK19**.
  - Woda (`water=False` w rejestrze): rzeka `Sokołda` (`w41552026`, `w199027358`, `499–908 m` od DK19), rowy (najbliższy `w781683906` `15,91 m` od DK19, przepust `w781683907` poza kaflem `14,89 m`), 6 stawów/zbiorników (najbliższy `w781683915` `31,34 m`). **0 przecięć z DK19**.

## Budowa świata, QA i budżety
- `build_world.py --region dk19-sokolka-18 --context --refresh-restrictions`: exit `0`, **574,1 s** (wewn. `523,9 s`): 64 GLB, **437 MiB High / 180 MiB Low** (cały katalog `world/`: `648,78 MiB`), `54 523` instancje, `40` łańcuchów / `19` skrzyżowań, `far_field`: `71 428` High / `7 364` Low tris (`964` budynki, `746` poligonów lasu, `101` linii energ., `56` słupów, `2` kominy; `ring_powiaty: ["2011"]`, brakujących `0`).
- `export-route.py`: `100 pkt / 200 m -> route_start.json`.
- `KRTG v2`: `7 561 B` (`dk19-sokolka-18_route.bytes`, nie commitowany zgodnie z ADR 0166).
- `terrain_walls > 0,15 m`: **0** (`max 0,0 m`).
- `road_consistency_qa`: **2** przypadki `lane_blind_end` **poza trasą** (`w34168062` na `j:n391943962` i `j:n391943958`), **0 na trasie DK19**.
- `road clearance`: `violations_after: 0`.
- `embankment_check` na DK19: 2 strony nasypu > 2,0 m (`L` `0–64 m` max `2,25 m`, `R` `0–58 m` max `2,19 m`), bariery wyemitowane (`embankment: 124 m`, `bridge: 30 m`, `approach: 48 m`).
- `route_obstacles`: `200 m`, `colliders: 0`, `visual: 0`, `no_surface_samples: 2` (skrajne punkty na obu szwach).
- **Weryfikacja wizualna GIS (obejrzane PNG/JPG)**:
  - 4 mapy `qa_report.py` (`docs/reports/map/dk19-sokolka-18_*.png`): oś DK19 pokrywa się z asfaltem na orto 2024 (`offset_median_m = -0,12 m`, `bdot10k_dist_m = 0,05 m`); na hillshade brak widocznego szwu między datami NMT 2025. Odstające automatyczne estymacje offsetu na `tertiary` (`-7,62`, `-9,88 m`) wynikają z jasnych pól obok wąskiej jezdni ~4 m — na kadrach oś leży na asfalcie.
  - 4 widoki `junction_topview.py` (`artifacts/tile-dk19-sokolka-18-s25/topview/*.jpg`): `dk19_corner.jpg` (DK19 2 pasy, P-1, P-7b, pobocze żwirowe, bariery, zjazd do posesji — pełna zgodność z orto; widoczna drobna linia bariery nieznacznie wychodząca poza wschodnią krawędź przy szwie `18→19`, do kontroli przy zszywaniu z `19`), `bridge_soko.jpg` (most `tertiary` nad Sokołdą z betonowym pomostem i barierami zgodny z orto), `blind_end_w34168062.jpg` (drogi żwirowe zgodne z orto), `village_d42.jpg` (droga `w28099413` zgodna z orto).
- **Testy budżetowe GIS** (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **`75 passed, 2 skipped` w `82,73 s` (exit `0`)**.

## Otwarte / do odbioru lidera
1. **Odbiór playera (Win64 + visual-qa High `clear`/`overcast`)** — nie wykonany w tej sesji (brak zgody na import i brak `game/Library` w worktree); status **oczekujący**.
2. Sprawdzenie ciągłości barier nasypu na szwie `18→19` (`x = 795403`) po zbudowaniu i integracji `dk19-sokolka-19` oraz weryfikacja relacji `17392007` na węźle `11764306193`.
3. `no_standalone_start: true` pozostawione zgodnie z ADR 0231 (199,7 m < 450 m).
4. Zgodność oznakowania HGV i nośności mostu `w34168061` w terenie pozostaje `UNVERIFIED` (dane wyłącznie z OSM/BDOT10k).
5. `grade_over_limit`: 1 łańcuch poza trasą DK19 (`c:w34167907:391940587-391940596`).
