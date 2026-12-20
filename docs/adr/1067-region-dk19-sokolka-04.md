# ADR 1067 — region `dk19-sokolka-04`: DK19 Wasilków – Sokółka, odcinek 4

Status: Proposed (agent `tile-dk19-sokolka-04-s25`, gałąź `tile-dk19-sokolka-04-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, plan `Data/Plans/d67-etap9/PLAN.md`. Numer ADR zmieniony z `0963` na `1067` (kolizja z istniejącym ADR).

## Kontekst
Kafel `dk19-sokolka-04` należy do etapu 9 planu Podlasia (`d67-etap9`, łańcuch DK19, zależność kolejki: `dk19-sokolka-03`). Przez kafel przebiega 1810,59 m drogi krajowej DK19 (`highway=trunk`, `ref=19`, `lanes=2`, `oneway=no`, `surface=asphalt`). W OSM widać też budowę S19 i wiadukt nad DK19; generator nie wstawia `highway=construction` do grafu.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(2, 5)`, `EPSG:2180` bbox `[781067, 605439, 783115, 607487]` (2048 × 2048 m), kotwica `(782091, 606463)`, wysokość kotwicy z NMT `origin.z = 152,50 m` (`PL-EVRF2007-NH`). Powiat TERYT `2002`.
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`rmdir`, dane main nienaruszone). Skopiowano 12/12 plików z `F:\kamion-archiwum\cache-prep\dk19-sokolka-04` (508,87 MiB) ze sprawdzeniem SHA-256 względem `Data/SourceManifests/` (`artifacts/tile-dk19-sokolka-04-s25/staging_sha256.json`). Zachowano `sources.authored.json` z pinem `nmt_year=2025`. Użyto `--offline-index` (ADR 0960, margines 32 m).
3. **Brak importu Win64 w tym kroku:** import Win64 i visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem. Plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/dk19-sokolka-04_route.bytes` (1,0 KB) wygenerowany lokalnie, niecommitowany (ADR 0166 i zakres oddania).

## Dane, styki NMT i audyt OSM
- **NMT (`wave-offline-nmt-dk19-sokolka-04`, 2025-05-12, `PL-EVRF2007-NH`):** 4 arkusze `N-34-107-A-b-4-3` (`77375e4193e7`), `N-34-107-A-b-4-4` (`04a3c9a49675`), `N-34-107-A-d-2-1` (`1bec62961b42`), `N-34-107-A-d-2-2` (`202f7f5b50ff`). `2049×2049`, `missing_samples=0`, zakres `135,72–180,91 m` (śr. `150,137 m`).
- **Zgodność roczników i SHA na szwach NMT:**
  - `dk19-sokolka-03` ↔ `04` (S): wspólne `N-34-107-A-d-2-1` (`1bec62961b42`), `N-34-107-A-d-2-2` (`202f7f5b50ff`) — identyczne SHA, rok 2025.
  - `dk19-sokolka-04` ↔ `05` (E): wspólne `N-34-107-A-b-4-4` (`04a3c9a49675`), `N-34-107-A-d-2-2` (`202f7f5b50ff`) — identyczne SHA, rok 2025.
- **ORTO (`wave-offline-orto-dk19-sokolka-04`, RGB 0,25 m, 2024):** `N-34-107-A-b-4-3` (`2024-05-28`), `N-34-107-A-b-4-4` (`2024-05-26`), `N-34-107-A-d-2-1` (`2024-05-28`), `N-34-107-A-d-2-2` (`2024-05-26`). `8192×8192`, `missing_pixels=0 / 67 108 864`.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń kafla `[23.21382, 53.23849, 23.24626, 53.25795]` i otoczenie ±4200 m `[23.16358, 53.20831, 23.29660, 53.28810]`.
- **Budynki w kaflu:** 44 (`gugik_lod1_2024`: 33, `bdot10k_storeys`: 4, `osm_levels`: 3, `default`: 4; wys. p50 `5,12 m`, max `15,44 m`). W `world`: `shed`: 23, `house`: 14, `office`: 4, `hall`: 3.
- **Mosty, woda, kolej, budowy, ograniczenia HGV (`podlaskie-261108.osm.pbf`):**
  - DK19: `maxaxleload=11.5`, `maxspeed` 90 (`w815064940`, 1647,854 m) potem 70 (`w1190043743`, 162,736 m). Brak `hgv=no`, `maxweight`, `maxheight`. Brak tagów w OSM nie gwarantuje legalności — dopuszczalność HGV pozostaje `UNVERIFIED`.
  - 0 relacji `type=restriction` (`turn_restrictions.json` puste po `--refresh-restrictions`).
  - Kolej `ref=6` (`way 34176695`) 203,2 m w kaflu, 1846,7 m od osi DK19. Rów `waterway=ditch` 56,5 m od osi. Rejestr bez flag rail/water — zgodne z odległością od trasy.
  - Budowa S19: 14 ways `highway=construction` w skanie kafla. `way 781124031` przecina oś DK19 w `(783114.32, 607094.16)` przy szwie E. Wiadukt OSM `1547623018` (`bridge=viaduct`, `landuse=construction`, obrys zamknięty 182,9 m) przecina DK19 w `(782780.832, 606386.182)` i `(782794.822, 606420.149)`. Pozostałe ways budowy 2,2–28,2 m od osi. Graf i `hero bridges applied []` — budowa i wiadukt poza siatką świata.

## Szwy planu i trasa dwukierunkowa
- `dk19-sokolka-03 → 04` (S): plan `(782389.538294, 605439.000000)` vs graf `Bw815064940:2097643584-2514964614:0s` `(782389.538, 605439.000)`, `z_terrain=155,04 m`, Δ=`0,0003 m`. Zgodne z węzłem kafla 03.
- `dk19-sokolka-04 → 05` (E): plan `(783115.000000, 607095.243446)` vs graf `Bw1190043743:2514964614-2102243337:0e` `(783115.000, 607095.243)`, `z_terrain=141,22 m`, Δ=`0,0004 m`.
- Przejazd DK19 (`oneway=no`) osiągalny w obu kierunkach (`03→05` i `05→03`), 3 węzły. `build_world --check-route`: OK. `export-route.py`: 906 pkt, `1810,29 m`.

## Wyniki `build_world`, QA i testy
- `build_world.py --region dk19-sokolka-04 --context --refresh-restrictions`: exit 0, `582 s` (slot `heavy` zajęty i zwolniony).
- Chunki: 64 GLB (`332,66 MiB` High / `79,22 MiB` Low), `217 949` instancji.
- Sieć: 8 łańcuchów, 2 skrzyżowania. `far_field`: High `89 799` tris, Low `9 808` tris.
- `terrain_walls_qa.json`: `0` ścian > 0,15 m (max `0,0 m`).
- `road_consistency_qa.json`: `2` przypadki `lane_blind_end` na skrzyżowaniu `j:n14076460738` (ways `1547649336`/`1547649337`), **`0` na trasie**.
- `road clearance`: `208 493` sprawdzonych, `violations_after: 0`.
- `KRTG v2`: `1,0 KB`, `11` węzłów / `9` krawędzi, 2 SCC (główna 8/7; lokalna sieć NE 3 węzły / 2 krawędzie poza główną składową).
- Lampy: OSM `0`, reguła `68` (`lamp_11m` 50, `lamp_8m` 9, stare 9). Bariery nasypu `642 m`. Słupki U-1a: 32 prawe.
- QA osi OSM–orto: `w815064940` przesunięcie mediana `0,0 m` (IQR `4,75`), `w1190043743` mediana `0,12 m` (IQR `6,00`). Klasyfikator szerokości z orto `17,5` / `24 m` jest obciążony jasnym pasem budowy; BDOT10k `7,1 m`; po clampie PTB2022 szerokość łańcucha DK19 `8,0 m`. `max_grade` DK19 `0,0503`.
- Budżet klatki (estymacja generatora `streetscape_qa.json`, `WORKING_VALUE`):
  - `route_s0151`: High `1 289 947` / Low `292 912` tris
  - `route_s0453`: High `1 516 270` / Low `348 265` tris
  - `route_s0754`: High `1 165 264` / Low `255 903` tris
  - `route_s1056`: High `1 582 474` / Low `305 519` tris
  - `route_s1358`: High `436 481` / Low `127 532` tris
  - `route_s1660`: High `996 844` / Low `176 184` tris
- Testy budżetowe GIS (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`): **75 passed, 2 skipped** w `85,91 s` (2 pominięcia wynikają z izolacji `Data/raw/derived` — brak `bialystok-industrial-c/world`).

## QA wizualne (bez Unity — import Win64 czeka na lidera)
Obejrzane PNG `qa_report.py`: cieniowanie NMT ciągłe, oś DK19 SW–NE, drogi lokalne NE, wyrobisko SE; na orto oś leży na jezdni, po zachodniej stronie jasny pas budowy; budynki skupione NE/SE.
`junction_topview.py` z chunków GLB (7 widoków: 4 węzły + oba szwy + wiadukt S19):
- Szew 03→04 i 04→05: wygenerowana jezdnia 2-pasowa z `P-1`/`P-7b` dochodzi do krawędzi kafla. Połowa widoku poza kaflem jest pusta (oczekiwane).
- Wiadukt S19 i pas budowy: na ortofoto 2024 widoczny jasny pas i przecięcie z DK19; w siatce świata tylko istniejąca DK19 na zielonym terenie.
- Skrzyżowania lokalne NE: układ żwirowy zbliżony do orto; `lane_blind_end` poza trasą.
**Odbiór playera (High clear + overcast, przejazd obu szwów w obie strony) oznaczony jako oczekujący.** Bazy playera przed budową nie było.

## Pliki oddane
`Data/Regions/dk19-sokolka-04/` (w tym `generated/*.json`, `route_start.json`, `junction_checks.authored.json`), `Data/SourceManifests/dk19-sokolka-04-far-field.manifest.json` (+ istniejące `*dk19-sokolka-04*.json`), ten ADR, STATUS.md. Dowody: `artifacts/tile-dk19-sokolka-04-s25/` (worktree + kopia w main). Duże produkty derived tylko w worktree — poza gitem. Nav bytes niecommitowane.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**.
2. Budowa S19 i wiadukt OSM `1547623018` są na ortofoto i w NMT, a nie w siatce (`highway=construction` poza `DRIVABLE`; wiadukt jako `landuse=construction`). Do decyzji korytarza: zostawić stan „istniejąca DK19” albo osobny etap geometrii budowy.
3. 68 lamp z reguły przy zerze lamp OSM — sprawdzić na orto przy odbiorze wizualnym.
4. 2× `lane_blind_end` poza trasą na `j:n14076460738`.
5. Estymacja klatki High `route_s1056` = `1 582 474` tris (hipoteza docs/06: High ≤ 1,5–2 mln) — `WORKING_VALUE`, pomiar dopiero w playerze.
6. Pełny raport szwów `qa/seams.py` dla par 03/04 i 04/05 po zbudowaniu sąsiada 05.
