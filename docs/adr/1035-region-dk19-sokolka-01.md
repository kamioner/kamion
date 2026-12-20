# ADR 1035 — region `dk19-sokolka-01`: DK19 Wasilków – Sokółka, odcinek 1

Status: Proposed (agent `tile-dk19-sokolka-01-s25`, gałąź `tile-dk19-sokolka-01-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, plan `Data/Plans/d67-etap9/PLAN.md`.
Uwaga numeru: zlecenie wskazało ADR 0962, ale `docs/adr/0962-ktl-cienie-i-osadzenie-drzew.md` jest zajęty; ten kafel dostaje pierwszy wolny numer 1035.

## Kontekst
Kafel `dk19-sokolka-01` należy do etapu 9 planu Podlasia (`d67-etap9`, łańcuch DK19, zależność kolejki: `dk8-wasilkow-03`). Przez północ kafla przebiega DK19 (`highway=trunk`, `ref=19`). Na wschodzie droga rozdziela się na dwie jezdnie jednokierunkowe. Południe i wschód zajmuje zabudowa miejscowości; zachód to dolina i zieleń.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(1, 3)`, `EPSG:2180` bbox `[779019, 601343, 781067, 603391]` (2048 × 2048 m), kotwica `(780043, 602367)`, wysokość kotwicy z NMT `origin.z = 126,38 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`rmdir`, dane main nienaruszone). Skopiowano 15/15 plików z `F:\kamion-archiwum\cache-prep\dk19-sokolka-01` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatu `2002`) ze sprawdzeniem SHA-256 względem `Data/SourceManifests/` (`artifacts/tile-dk19-sokolka-01-s25/staging_sha256.json`). Zachowano `sources.authored.json` z pinem `nmt_year: 2025`. Użyto `build_region.py --region dk19-sokolka-01 --offline-index` (ADR 0960, margines 32 m).
3. **Powiaty:** `teryt_powiat: '2002'`. Paczki `2061` tylko dla `far_field` w buforze ±4200 m (plan `paczki-powiatowe.csv`).
4. **Brak importu Win64 w tym kroku:** import Win64 i visual-qa High (`clear` + `overcast`) w silniku Unity oczekują na uzgodnienie z liderem. Plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/dk19-sokolka-01_route.bytes` (23,2 KB) został wygenerowany lokalnie i nie jest commitowany (ADR 0166).

## Dane, styki NMT i audyt OSM
- **NMT (`wave-offline-nmt-dk19-sokolka-01`, 2025-05-12, `PL-EVRF2007-NH`):** 4 arkusze `N-34-107-A-d-1-4`, `N-34-107-A-d-2-3`, `N-34-107-A-d-3-2`, `N-34-107-A-d-4-1`. `2049×2049`, `missing_samples=0`, zakres `116,22–152,47 m` (śr. `129,605 m`).
- **Zgodność roczników i SHA na szwie z `dk8-wasilkow-03`:** wspólne `N-34-107-A-d-1-4` (`5388a9245eae`) i `N-34-107-A-d-3-2` (`1b7917c49d52`) — identyczne SHA i data `2025-05-12`. Kolumna zachodnia tego kafla vs wschodnia sąsiada (main `derived`, tylko odczyt): `dz_abs_max = 0,00055 m` (kwantyzacja R16), `n(|dz|>0,01 m) = 0`. Rzędna na szwie DK19: `123,320 m`.
- **ORTO (`wave-offline-orto-dk19-sokolka-01`, RGB 0,25 m):** `N-34-107-A-d-1-4` i `A-d-3-2` z `2024-05-27`, `A-d-2-3` i `A-d-4-1` z `2024-05-28`. Wspólne z sąsiadem `A-d-1-4` (`5792c6c9d225`) i `A-d-3-2` (`9728c4162881`) — identyczne SHA. `8192×8192`, `missing_pixels=0 / 67 108 864`.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń `[23.17962, 53.20285, 23.21202, 53.22230]` i pierścień ±4200 m `[23.12944, 53.17268, 23.26230, 53.25244]`.
- **Budynki:** 1312 (`gugik_lod1_2024`: 1010, `bdot10k_storeys`: 125, `osm_levels`: 30, `default`: 147; wys. `2,07–17,89 m`, p50 `6,0 m`). W `world`: `house` 762, `shed` 310, `office` 186, `block` 42, `hall` 12, docks 9.
- **Mosty, budowy, HGV (`podlaskie-261108.osm.pbf`):**
  - Most DK19 `1022405627` 17,182 m nad `drain 266121468` (plan `mosty.csv`). Dodatkowo wiadukt `unclassified` `207884167` (78,775 m) nad DK19 oraz most `residential` `255046610` (16,932 m).
  - 0 budów (`construction`/`proposed`).
  - DK19: `maxaxleload=11.5` na wszystkich krawędziach `ref=19`; brak `hgv=no`, `maxweight`, `maxheight`. Brak tagu w OSM nie gwarantuje legalności — dopuszczalność HGV pozostaje `UNVERIFIED`.
  - 5 relacji `type=restriction` (m.in. `only_straight_on` 9256198 na `n1166095500`).

## Szwy planu i trasa dwukierunkowa
- `dk8-wasilkow-03 → dk19-sokolka-01` (W): plan `(779019.000000, 603139.875021)` vs graf `Bw703484277:2181277825-9429481778:0s` `(779019.000, 603139.875)`, Δ=`0,000 m`. Drugie przecięcie zachodniej granicy: way `305194000` w `(779019.000, 602838.883)` — zgodnie z celem odbioru w `PLAN.md`.
- `dk19-sokolka-01 → dk19-sokolka-02` (E): plan `(781067.000000, 603228.853691)` vs `Bw448011883:…:0e` Δ=`0,0003 m`; plan `(781067.000000, 603242.444576)` vs `Bw569433543:…:0s` Δ=`0,0004 m`; rozstaw jezdni `13,591 m`.
- `build_world --check-route`: tam i powrót OK (8 węzłów w każdą stronę). `export-route.py`: 1046 pkt, `2090,38 m`. Pokrycie trasy OSM lanes/maxspeed/surface `100 %`.

## Wyniki `build_world`, QA i testy
- `build_world.py --region dk19-sokolka-01 --context --refresh-restrictions`: exit 0, `1955,5 s` (slot `heavy`).
- Chunki: 64 GLB (`541 MiB` High / `196 MiB` Low). Sieć: 217 łańcuchów / 101 skrzyżowań.
- `far_field`: High `85 229` tris, Low `10 409` tris.
- `terrain_walls_qa.json`: `0` ścian > 0,15 m (max `0,0 m`).
- `road_consistency_qa.json`: 9 przypadków (`lane_blind_end` 8, `marking_off_carriageway` 1 na P-7b way `203936139` przy wschodnim szwie powrotu), **`0` na trasie eksportu tam**. Way `305194000` ma `lane_blind_end` poza trasą DK19.
- `road clearance`: `114 516` sprawdzonych, `violations_after: 0`.
- `KRTG v2`: `23,2 KB`, 224 węzły / 254 krawędzie; główna składowa 203/238; off-reach: Jelenia, Myśliwska.
- Budżet klatki (estymacja generatora `streetscape_qa.json`, WORKING_VALUE):
  - `route_s0149`: High `1 101 658` / Low `382 601` tris
  - `route_s0448`: High `1 384 747` / Low `437 239` tris
  - `route_s0746`: High `1 187 819` / Low `436 437` tris
  - `route_s1045`: High `1 298 498` / Low `359 109` tris
  - `route_s1343`: High `1 370 306` / Low `274 940` tris
  - `route_s1641`: High `1 344 432` / Low `240 308` tris
  - `route_s1940`: High `942 241` / Low `155 269` tris
- QA map (`qa_report.py`, obejrzane): oś DK19 na orto — przesunięcie mediana `−0,88 m` (IQR `0,38`) na `w703484277`, `−0,62 m` na wschodniej jezdni 3-pasowej, `−1,75 m` (IQR `0,12`) na jednopasowej `w208063122`. Kościelna `+5,69` / `+6,75 m` — poza trasą, detektor szerokiej nawierzchni (`WORKING_VALUE`).
- Widoki `junction_topview.py` (obejrzane): DK19 dochodzi ciągłą jezdnią do obu szwów; most DK19 ma pomost i bariery; rozdział jezdni przy `n1166095500` zgodny z orto; wiadukt `207884167` krzyżuje DK19 — skrajnia i spód do odbioru w playerze.
- Testy budżetowe GIS: **75 passed, 2 skipped** w `96,41 s`.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**. Brak bazy „przed” dla nowego kafla.
2. Przejazd obu szwów w obie strony, most DK19, wiadukt `207884167` i skrajnia — geometria po imporcie `UNVERIFIED`.
3. `marking_off_carriageway` P-7b na `w203936139` przy wschodnim szwie powrotu — sprawdzić przy odbiorze `dk19-sokolka-02`.
4. `lane_blind_end` na way `305194000` przy zachodniej granicy (poza trasą DK19) — PLAN.md wymaga otwierania tylko rzeczywiście podłączonych wylotów.
5. Duże produkty (`heightmap`, orto, GLB) zostają w prywatnym `Data/raw/derived` worktree; przed usunięciem worktree skopiować kafel do main (`robocopy`, AGENT-RULES 7a).
