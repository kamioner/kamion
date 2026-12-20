# ADR 1068 — region `dk19-sokolka-05`: DK19 Wasilków – Sokółka, odcinek 5

Status: Proposed (agent `tile-dk19-sokolka-05-s25`, gałąź `tile-dk19-sokolka-05-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, ADR 1033, plan `Data/Plans/d67-etap9/PLAN.md`.
Uwaga numeru: audyt 20.12 (`codex-korytarze-dokoncz-s25`) zmienił numer z `0964` na `1068`, bo `0964` kolidował z istniejącym ADR w `docs/adr/`.

## Kontekst
Kafel `dk19-sokolka-05` należy do etapu 9 planu Podlasia (`d67-etap9`, łańcuch DK19, zależność kolejki: `dk19-sokolka-04`). Przez północno-zachodni narożnik przebiega DK19 (`highway=trunk`, `ref=19`). Reszta kafla to las, pola i zabudowa przy drogach lokalnych na południu.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(3, 5)`, `EPSG:2180` bbox `[783115, 605439, 785163, 607487]` (2048 × 2048 m), kotwica `(784139, 606463)`, wysokość kotwicy z NMT `origin.z = 169,84 m` (`PL-EVRF2007-NH`).
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (`cmd /c rmdir`, dane main nienaruszone). Skopiowano 12/12 plików z `F:\kamion-archiwum\cache-prep\dk19-sokolka-05` (4 NMT 2025, 4 ORTO 2024, `podlaskie-261108.osm.pbf`, BDOT10k / LoD1 2024 / LoD2 2017 dla powiatu `2002`) ze sprawdzeniem SHA-256 względem `Data/SourceManifests/` (`artifacts/tile-dk19-sokolka-05-s25/staging_sha256.json`). Zachowano `sources.authored.json` z pinem `nmt_year: 2025`. Użyto `build_region.py --region dk19-sokolka-05 --offline-index` (ADR 0960, margines 32 m).
3. **Powiaty:** `teryt_powiat: '2002'`. Paczki `2002` dla kafla i `far_field` (plan `paczki-powiatowe.csv`).
4. **Via trasy:** pierwotny `via_epsg2180 = [783237.7790844813, 607291.0333128328]` leżał 1,83 m od węzła T `n2102243337`. `_route_via_stops` przez ścisłe `if distance != closest` wybierał skierowaną krawędź wsteczną i wymuszał zawrotkę (pierwszy `export-route`: 465 pkt, 930 m, ścieżka start→via→start→via→end). Ten sam błąd co ADR 1033. Obejście authored: `via_epsg2180 = [[783238.75, 607292.582]]` (węzeł `n2102243337`). Po zmianie `--check-route` daje 3 węzły, tam i powrót `462,205 m`. Poprawka tolerancji float w generatorze zostaje poza zakresem tego kafla.
5. **Brak importu Win64 w tym kroku:** import Win64 i visual-qa High (`clear` + `overcast`) w silniku Unity oczekują na uzgodnienie z liderem. Plik `game/Assets/_Project/UI/Resources/CabDisplay/Nav/dk19-sokolka-05_route.bytes` (5,2 KB) został wygenerowany lokalnie i nie jest commitowany (ADR 0166).

## Dane, styki NMT i audyt OSM
- **NMT (`wave-offline-nmt-dk19-sokolka-05`, `PL-EVRF2007-NH`):** 4 arkusze. `N-34-107-A-b-4-4` i `N-34-107-A-d-2-2` z `2025-05-12`; `N-34-107-B-a-3-3` i `N-34-107-B-c-1-1` z `2025-05-21`. `2049×2049`, `missing_samples=0`, zakres `138,34–186,53 m` (śr. `160,671 m`), `sha256_r16 = f691613a31f2d4a5c5af97f59453bd91ac0a929568fd86ecacf3c4ce006b8f26`.
- **Zgodność SHA na szwach:** z `dk19-sokolka-04` wspólne NMT `A-b-4-4` (`04a3c9a49675`) i `A-d-2-2` (`202f7f5b50ff`); z `dk19-sokolka-06` wspólne NMT `A-b-4-4` (`04a3c9a49675`) i `B-a-3-3` (`a75ee9d57834`). Identyczne SHA w manifestach sąsiadów.
- **ORTO (`wave-offline-orto-dk19-sokolka-05`, RGB 0,25 m):** wszystkie 4 arkusze z `2024-05-26` (tytuł PNG `qa_report.py` podaje `2024-05-27`; obowiązuje data z manifestu). `8192×8192`, `missing_pixels=0 / 67 108 864`, `sha256 = ccbde2d549e458c13fc245f539d7f3b227a6f70fb2f7b9f87a60198382f9d339`. Wspólne orto: z 04 `A-b-4-4` (`475dc063d58e`) i `A-d-2-2` (`ff15efe05f65`); z 06 `A-b-4-4` (`475dc063d58e`) i `B-a-3-3` (`82f8a6a4c02f`).
- **Zakres OSM:** `podlaskie-261108.osm.pbf`, okno `(22.19, 52.96, 23.65, 53.66)` pokrywa rdzeń i pierścień ±4200 m.
- **Graf:** 54 węzły, 49 krawędzi, 8,42 km, 5 słabych składowych, największa 40 węzłów, 16 węzłów brzegowych, 0 krawędzi zerowej długości, 0 ostrych wierzchołków.
- **Budynki:** 243 (`gugik_lod1_2024`: 160, `bdot10k_storeys`: 40, `osm_levels`: 7, `default`: 36; wys. p50 `5,38 m`, max `10,31 m`; footprint `bdot10k` 200 / `osm` 43). W `world`: `house` 101, `shed` 102, `office` 39, `hall` 1, docks 0.
- **Mosty, budowy, HGV (`podlaskie-261108.osm.pbf`):**
  - Mosty w grafie: 0. Budowy (`construction`/`proposed`): 0. Relacje `type=restriction`: 0.
  - DK19 way `1190043743`: 2 krawędzie, `462,205 m`, `lanes=2`, `maxspeed=70`, `surface=asphalt`, szerokość BDOT `7,1 m`, `maxaxleload=11.5`. Brak `hgv=no`, `maxweight`, `maxheight`. Brak tagu w OSM nie gwarantuje legalności — dopuszczalność HGV pozostaje `UNVERIFIED`.

## Szwy planu i trasa dwukierunkowa
- `dk19-sokolka-04 → dk19-sokolka-05` (W): plan `(783115.000000, 607095.243446)` vs graf `Bw1190043743:2514964614-2102243337:0s` `(783115.000, 607095.243)`, Δ=`0,000446 m`, z=`141,22 m`. Drugie przecięcie zachodniej granicy: residential way `200232445` w `(783115.000, 607319.397)`.
- `dk19-sokolka-05 → dk19-sokolka-06` (N): plan `(783360.275746, 607487.000000)` vs `Bw1190043743:2102243337-2097643577:0e` `(783360.276, 607487.000)`, Δ=`0,000254 m`, z=`144,38 m`. Drugie przecięcie północnej granicy: unclassified way `229264421` w `(783481.939, 607487.000)`.
- `build_world --check-route`: `trasa OK (3 węzłów)`. Tam i powrót: 3 unikalne węzły, `462,205 m` w każdą stronę. `export-route.py`: 232 pkt, `462,21 m`. Pokrycie trasy OSM lanes/maxspeed/surface `100 %`.

## Wyniki `build_world`, QA i testy
- `build_world.py --region dk19-sokolka-05 --context --refresh-restrictions`: exit 0, `610,8 s` (slot `heavy`).
- Chunki: 64 GLB (`376 MiB` High / `116 MiB` Low). Sieć: 46 łańcuchów / 20 skrzyżowań.
- `far_field`: High `84 608` tris, Low `10 413` tris. Manifest: `Data/SourceManifests/dk19-sokolka-05-far-field.manifest.json`.
- `terrain_walls_qa.json`: `0` ścian > 0,15 m (max `0,0 m`).
- `road_consistency_qa.json`: 2 przypadki `lane_blind_end` poza trasą przy `j:n2097630869` (ways `99900113` i `229264430`), **`0` na trasie eksportu**.
- `road clearance`: `187 404` sprawdzonych, `violations_after: 0`.
- `KRTG v2`: `5,2 KB`, 54 węzły / 49 krawędzi; główna składowa 40/39; off-reach 14 węzłów / 10 krawędzi.
- Znak A-7 przy `j:n2102243337` odrzucony (podejście `127 m` < 150 m).
- Budżet klatki (estymacja generatora `streetscape_qa.json`, WORKING_VALUE):
  - `route_s0077`: High `973 025` / Low `192 973` tris
  - `route_s0231`: High `921 775` / Low `203 799` tris
  - `route_s0385`: High `311 947` / Low `84 189` tris
- QA map (`qa_report.py`, obejrzane): oś DK19 na orto — przesunięcie mediana `−0,12 m` (IQR `3,00`, jezdnia ~`9,2 m`) na `w1190043743:2514964614-2102243337` i `−0,50 m` (IQR `1,62`, jezdnia ~`8,0 m`) na `w1190043743:2102243337-2097643577`. Odległość od BDOT `1,44 m` / `0,53 m`. Nachylenie terenu p50 `4,02°` / p99 `29,73°`. Rzędna trasy `141,17–144,37 m`.
- Widoki `junction_topview.py` (obejrzane): DK19 2-pasowa z linią przerywaną dochodzi do obu szwów i pokrywa się z orto; T przy `n2102243337` ma ramię żwirowe zgodne z orto; zachodni wlot residential i północny unclassified pokrywają się z orto. Render świata w topview jest płaską zielenią bez koron drzew — odbiór koron i oświetlenia zostaje na player.
- Testy budżetowe GIS: **75 passed, 2 skipped** w `89,03 s`.

## Otwarte do odbioru i szlifu
1. Import Win64 i visual-qa High (`clear` + `overcast`) po uzgodnieniu z liderem — odbiór playera **oczekujący**. Brak bazy „przed” dla nowego kafla.
2. Przejazd obu szwów w obie strony i skrzyżowanie T `n2102243337` — geometria po imporcie `UNVERIFIED`.
3. `lane_blind_end` na ways `99900113` i `229264430` przy `j:n2097630869` (poza trasą DK19, południowa krawędź kafla).
4. Duże produkty (`heightmap`, orto, GLB) zostają w prywatnym `Data/raw/derived` worktree; przed usunięciem worktree skopiować kafel do main (`robocopy`, AGENT-RULES 7a).
5. Rozważyć poprawkę tolerancji float w `tools/worldgen/roads/build_world.py::_route_via_stops` (ADR 1033).

## Następny krok dla lidera
1. Przejrzeć i scalić `tile-dk19-sokolka-05-s25` (`git merge --no-ff tile-dk19-sokolka-05-s25`).
2. Uzgodnić import Win64: `pwsh scripts/import-region.ps1 -Region dk19-sokolka-05`, potem `pwsh scripts/visual-qa.ps1 -Scene WorldC -Tier High -Lighting clear` oraz `-Lighting overcast`.
3. Skopiować `Data/raw/derived/dk19-sokolka-05/` z worktree przed jego usunięciem.
