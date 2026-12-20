# ADR 1046 — region `s19-krynice-02`: S19 — węzeł Dobrzyniewo

Status: Proposed (agent `tile-s19-krynice-02-s25`, gałąź `tile-s19-krynice-02-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, plan `Data/Plans/d67-etap7/PLAN.md`.

## Kontekst
Kafel `s19-krynice-02` należy do etapu 7 planu Podlasia (`d67-etap7`, łańcuch S19, zależność kolejki: `s19-krynice-01`, `dk65-05`). Przez kafel przebiegają dwie jednokierunkowe jezdnie główne `highway=primary`, `ref=65` (4 krawędzie grafu, `3135,472 m` łącznie, `oneway=yes`, `maxspeed=100`, `maxaxleload=11.5`, `surface=asphalt`): kierunek `tam` (`1580,507 m`, 3→2 pasy) oraz kierunek `powrot` (`1554,965 m`, 2→3 pasy). Pozostałą sieć tworzą drogi `unclassified` (`5540,21 m`, 18 krawędzi), `residential` (`2667,171 m`, 16 krawędzi) i `service` (`2294,907 m`, 15 krawędzi); łącznie `61` węzłów, `53` krawędzie (`13637,76 m`) i `406` budynków.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(-4,3)`, `EPSG:2180` bbox `[768779, 601343, 770827, 603391]` (`2048 × 2048 m`), kotwica `(769803.0, 602367.0)`, wysokość kotwicy z NMT `origin.z = 149,84 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`cmd /c rmdir`, dane main nienaruszone) i utworzono prywatne katalogi. Skopiowano `13/13` plików (`489,18 MB`) z `F:\kamion-archiwum\cache-prep\s19-krynice-02` (`robocopy exit=3`: 3 NMT 2025, 3 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatów `2002` i `2061`). Weryfikacja rozmiarów i SHA-256 względem `Data/SourceManifests/` (`artifacts/tile-s19-krynice-02-s25/staging_sha256.json`): **`ok=13, bad=0, unchecked=0`**. Do prywatnego `Data/raw/derived/` skopiowano również tylko do odczytu cache OSM `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl`. Brak `sources.authored.json` (jednolity rocznik NMT `2025-05-25`). `ingest.py` zakończył się oczekiwanym `exit=1` (`accepted offline index; run build_region.py --offline-index`).
3. **Powiat:** rdzeń w 100 % w powiecie `2002` (białostocki); powiat `2061` używany wyłącznie w otoczeniu `far_field` (±4200 m).
4. **Brak importu Win64 w tym kroku:** import Win64 oraz visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem — odbiór playera jest **oczekujący**. Wygenerowany plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s19-krynice-02_route.bytes` (`6,6 KB`) nie jest commitowany (zgodnie z ADR 0166 i zakresem oddania).
5. **Flagi rejestru:** `regions.py` pozostawiono z `water=False` i `rail=False` — audyt PBF (+50 m) potwierdził `0` linii kolejowych i brak nazwanych cieków (`drain=9`, `ditch=2`, `3` przepusty `tunnel=culvert`).

## Dane, styki NMT/ORTO i audyt OSM
- **NMT (`wave-offline-nmt-s19-krynice-02`, 2025-05-25, `PL-EVRF2007-NH`):** 3 arkusze `N-34-107-A-c-1-3`, `N-34-107-A-c-1-4`, `N-34-107-A-c-3-2`. Siatka `2049×2049`, `missing_samples=0`, zakres `126,46–175,50 m` (śr. `145,31 m`).
- **ORTO (`wave-offline-orto-s19-krynice-02`, RGB 0,25 m, 2024-05-27):** mozaika `8192×8192`, `missing_pixels=0 / 67 108 864`, `EPSG:2180`.
- **Zgodność roczników i SHA na szwach NMT/ORTO z sąsiadami:**
  - `s19-krynice-02 ↔ s19-krynice-01` (S, `y=601343`): wspólne NMT `1-3` (`04a41872b658`), `1-4` (`d1f9633cc78b`), `3-2` (`03eaec4ebb4d`), wszystkie `2025-05-25`; wspólne ORTO `1-3` (`aaa3525d78f5`), `1-4` (`54f7b9db90f6`), `3-2` (`0810dec562de`), wszystkie `2024-05-27`. Identyczne SHA.
  - `s19-krynice-02 ↔ dk65-05` (W, `x=768779`): wspólne NMT `1-3` (`04a41872b658`, `2025-05-25`) i ORTO `1-3` (`aaa3525d78f5`, `2024-05-27`). Identyczne SHA.
  - `s19-krynice-02 ↔ dk65-06` (narożnik NW): wspólne NMT `1-3` (`04a41872b658`, `2025-05-25`) i ORTO `1-3` (`aaa3525d78f5`, `2024-05-27`). Identyczne SHA.
- **Uwaga dot. aktualności rastrów względem S19:** NMT (`2025-05-25`) i ORTO (`2024-05-27`) pochodzą sprzed otwarcia S19 (`20.10.2026` wg `Data/Plans/d67-etap7/PLAN.md`). W PBF (`2026-11-08`) osie S19/DK65 są już otagowane jako otwarte `highway=primary`, `ref=65` (bez `highway=construction`). Niweleta, pasy łącznic i roboty ziemne wymagają późniejszego odbioru wizualnego/terenowego.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` obejmuje rdzeń `[23.02665, 53.20817, 23.05899, 53.22758]` i pierścień ±4200 m `[22.96042, 53.16834, 23.12539, 53.26736]`.
- **Budynki:** `406` (`bdot10k`: 357, `osm`: 49; źródła wysokości: `gugik_lod1_2024`: 281, `bdot10k_storeys`: 76, `default`: 36, `osm_levels`: 13; wys. `2,35–10,49 m`). W `world`: `shed`: 189, `house`: 170, `office`: 39, `hall`: 8, `docks`: 0. Dachy domów: `gable:lod1`: 51, `gable:lod2`: 51, `gable:lod1+multi`: 25, `hip:lod2`: 17, `hip:lod1`: 13, `gable:lod2+multi`: 6, `gable:lod2_ridge`: 6, `gable:lod2_ridge+multi`: 1.
- **Mosty, kolej, woda, budowy, ograniczenia HGV (`podlaskie-261108.osm.pbf`, bufor +50 m):**
  - `1` most lokalny: `w1082826812` (ul. `Klonowa`, `residential`, `bridge=yes`, `layer=1`, `7,808 m`, `surface=compacted`). Brak mostów na S19/DK65; `hero bridges: applied=[], stale=[]`.
  - `0` linii kolejowych, `0` przejazdów kolejowych.
  - Woda: `drain=9`, `ditch=2`, `culverts=3`, brak nazwanych cieków.
  - `1` budowa lokalna: `w406675608` (ul. `Strumykowa`, `highway=construction`, `construction=unclassified`, `425,517 m`). Brak `construction` na S19/DK65.
  - `0` relacji `type=restriction` (potwierdzone przez `--refresh-restrictions`).
  - Ograniczenia HGV w buforze: brak `hgv=no`, `maxweight`, `maxheight`, `maxlength`. Na 4 odcinkach `primary ref=65` tag `maxaxleload=11.5`. Dwie drogi `service` mają `access=no` (`w1458044074` `1069,488 m`, `w1570155955` `39,975 m`). Jeden węzeł `barrier=gate`: `n14304143998` `(768902.42, 602616.41)`. Brak tagów zakazu nie dowodzi braku zakazów w terenie — dopuszczalność HGV pozostaje `UNVERIFIED`.
  - Miejscowości: `Krynice` (village, pop. 320), `Bohdan` (village), `Zaolzie` (hamlet).

## Szwy planu i trasa dwukierunkowa
| Kierunek | Z → do | Plan (EPSG:2180) | Węzeł grafu | Δ [m] | `z_terrain` [m] | Pasy / way |
|---|---|---|---|---:|---:|---|
| `tam` | `s19-krynice-01 → s19-krynice-02` | `(769515.027354, 601343.0)` | `Bw1457994926:13371361419-10712325680:0s` | `0,0004` | `131,73` | `3` / `1457994926` |
| `tam` | `s19-krynice-02 → dk65-05` | `(768779.0, 602684.589012)` | `Bw1151531612:10712325680-4236127178:0e` | `0,0000` | `147,28` | `2` / `1151531612` |
| `powrot` | `dk65-05 → s19-krynice-02` | `(768779.0, 602664.805410)` | `Bw1151531613:4236127177-10711806890:0s` | `0,0004` | `146,82` | `2` / `1151531613` |
| `powrot` | `s19-krynice-02 → s19-krynice-01` | `(769500.584902, 601343.0)` | `Bw1151531597:10711806890-13371361418:0e` | `0,0001` | `131,64` | `3` / `1151531597` |

- Trasa `tam` (1580,507 m, 2 krawędzie: `1457994926` 53,698 m → `1151531612` 1526,809 m) i `powrot` (1554,965 m, 2 krawędzie: `1151531613` 1390,100 m → `1151531597` 164,865 m) są w pełni przejezdne z poszanowaniem `oneway=yes`.
- `route_endpoints.json`: wszystkie punkty (`start`, `via0`, `end`) przyciągają się z `delta=0,0 m`. `--check-route`: `s19-krynice-02: trasa OK (3 węzłów)`.
- `route_start.json` (eksport `export-route.py`): `791` punktów, `1581,97 m` (zgodne z `1580,507 m` na grafie).

## Wyniki `build_world`, QA i testy
- `build_world.py --region s19-krynice-02 --context --refresh-restrictions`: exit `0`, `640,7 s` (z `--check-route` i `export-route.py`: `691,5 s`; slot `heavy` `3/5` zajęty i zwolniony w `finally`).
- Chunki: `64` GLB High (`493,98 MiB`) + `64` Low (`222,18 MiB`), `115 178` instancji.
- `far_field`: High `62 235` tris (`4,38 MB`), Low `7 377` tris (`0,42 MB`); `1562` budynków (`office`: 1222, `house`: 176, `hall`: 156, `block`: 8), `536` poligonów leśnych, `111` linii (`4` HV BDOT, `13` MV w pobliżu, `90` słupów MV, `39` słupów HV, `6` masztów, `3` kominy, `unwired_power_pylons=0`).
- `terrain_walls_qa.json`: `2` ściany > `0,15 m` (`max_m=0,557`, `p99_m=0,557`, obie `steep_grass:verge_grass` na krawędzi zachodniej `e=-1023,9/-1024,0, n=309,1/309,2` przy `c:w1151531612`).
- `road clearance`: `99 215` sprawdzonych, `153` przesuniętych, `0` obniżonych, `43` przesunięte+obniżone, `18` usuniętych, `removed_final: 1`, `violations_after: 0`.
- `roads_qa.json`: `41` łańcuchów, `16` skrzyżowań. Obie jezdnie `primary ref=65`: `max_grade=0,0372` (`w1151531597:10711806890-13371361418`, `1554,9 m`, `w=[7.5, 11.0]`) i `0,0366` (`w1151531612:10712325680-4236127178`, `1580,5 m`, `w=[7.5, 11.75]`). Jedyny `grade_over_limit`: krótka droga `service` `access=no` (`c:w1570155955:10712325571-14304143999`, `39,2 m`, `max_grade=0,1689`). `seam_tapers` ×2 na szwie zachodnim z `dk65-05` (`c:w1151531602`, `c:w1511770483`, offset `0,25 m`).
- **`road_consistency_qa.json`: `count=0`, `by_kind={}`, `cases=[]`** (sprawdzono `39 523` próbek pasów, `24 692` trójkątów krawężników, `1135` trójkątów oznakowania, `508` obiektów).
- `KRTG v2`: `6,6 KB`, `61` węzłów / `53` krawędzi (`oneway=4`), `0` relacji via-node/via-way, `13` SCC (główna `26/26`, off-reach `35/27`: `Dębowa`, `Klonowa`).
- `verge flora` (ADR 0324): `26 992` tris (`4` sekcje); `field crops` (ADR 0334 r3): `43 618` tris (`11` chunków z kartami, kukurydza `47` pasów + `baulk_sward` `11 502` roślin).
- Estymacja klatki (`streetscape_qa.json`, `mesh_budget.frame_estimate`, vs `docs/06` §6 — wszystkie w budżecie!):
  - `route_s0158`: High `1 214 611` / Low `394 206` tris (61 mat.)
  - `route_s0474`: High `1 354 764` / Low `412 484` tris (69 mat.)
  - `route_s0790`: High `1 085 893` / Low `358 623` tris (69 mat.)
  - `route_s1106`: High `1 727 046` / Low `353 356` tris (65 mat.)
  - `route_s1422`: High `505 033` / Low `149 374` tris (63 mat.)
  - `edge-west`: High `339 839` / Low `114 586` tris (47 mat.); `edge-east`: High `891 006` / Low `142 659` tris (6 mat.)
  - `edge-south`: High `297 508` / Low `88 123` tris (17 mat.); `edge-north`: High `430 059` / Low `92 988` tris (31 mat.)
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **`75 passed, 2 skipped` w `67,93 s`**.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. Dwie ściany terenu `steep_grass:verge_grass` (`0,557 m`, `0,554 m`) na krawędzi zachodniej `x=768779` przy `c:w1151531612` (`e=-1023,9/-1024,0, n=309,1/309,2`) — zweryfikować styk z `dk65-05` po imporcie obu kafli jednocześnie.
3. Weryfikacja rzeczywistego oznakowania, pasów pomocniczych (zwężenie 3→2 / rozszerzenie 2→3) i niwelety po otwarciu S19 (20.10.2026) — obecne NMT/ORTO pochodzą z 2025/2024 r.
4. `grade_over_limit` na krótkiej drodze `service` `access=no` (`w1570155955`, `39,2 m`, `0,1689`) — bez wpływu na przejazd S19/DK65.
5. Pomiar wydajności i pamięci w playerze Win64 na docelowej konfiguracji PC (wszystkie estymacje mieszczą się w hipotezach `docs/06` §6).
