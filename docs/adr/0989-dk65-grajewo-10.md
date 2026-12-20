# ADR 0989 — kafel `dk65-grajewo-10` (DK65 Mońki – Grajewo, odcinek 10, plan d67-etap3)
Status: przyjęty do odbioru GIS (gałąź `tile-dk65-grajewo-10-s25`, 2026-12-20); odbiór playera (import Win64 + visual-qa High clear/overcast) **oczekuje na uzgodnienie z liderem**. Bez zmian w `ProjectSettings/`, `Packages/`, asmdef, `regions.py` ani `.meta`.
Powiązane: ADR 0203 (siatka), 0166 (potok regionu ≠ C), 0209 (pin NMT / szew), 0217 (kolej), 0960 (luki NMT/PRG), plan `Data/Plans/d67-etap3/PLAN.md`, kolejka `queue.csv` (zależność: `dk65-grajewo-09`).

## Decyzja
1. **Region** `dk65-grajewo-10`: EPSG:2180 [738059, 630015, 740107, 632063], origin (739083, 631039, **113,28 m** PL-EVRF2007-NH z NMT), powiat 2004 (`teryt_powiat_extra: ['2008']`). Rejestr bez flag `rail`/`water`; `definition_only` zdjęte przez `build_region`. Brak `sources.authored.json` → brak pinu NMT; użyto `wave-offline-nmt/orto-dk65-grajewo-10` (orto oba 2025-05-27; NMT mieszane: `N-34-94-C-a-2-1` **2025-05-27** `blad_sr_wys=0.13 m`, `N-34-94-C-a-2-2` **2024-06-27** `blad_sr_wys=0.50 m`).
2. **Staging prywatny** (cache `F:\kamion-archiwum\cache-prep\dk65-grajewo-10` tylko do odczytu): własny `artifacts/tile-dk65-grajewo-10-s25/stage.ps1`. Junctiony `Data/raw/{gugik,osm,derived}` odpięte przez `rmdir` (main nietknięty), skopiowane **11/11** plików (2 ASC NMT, 2 TIF orto 0,25 m RGB, BDOT10k/LoD1-2024/LoD2-2017 powiatów 2004 i 2008, PBF `podlaskie-261108`), wszystkie zweryfikowane SHA-256 + rozmiarem przed i po kopii; cross-check `dk65-grajewo-10.gugik-availability.json` vs manifesty falowe OK. Kesz OSM `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` (101 898 964 B) skopiowany read-only z main do prywatnego `derived`.
3. **Build** (`scripts/cli-jobs/wgpy.cmd`, cwd = worktree): `ingest.py` → rc 1 „accepted offline index"; `build_region.py --offline-index` → exit 0 (22 s); pod slotem `heavy` (zwolniony w `finally`): `build_world.py --context --refresh-restrictions` → exit 0 (**660,1 s**), `--check-route` → OK (4 węzły), `export-route.py` → **1134 pkt, 2266 m** (`route_start.json`).

## Wyniki (zmierzone)
- **Graf**: **9 węzłów, 8 krawędzi, 0 budynków** (cały kafel to las sosnowy, dolina Kanału Rudzkiego i pola w NE — potwierdzone na orto i w BDOT10k/OSM).
  - DK65 `primary ref=65` (way `1163944063` 565,6 m + `58807380` 1513,6 m i 187,2 m), 2 pasy, asphalt, BDOT10k `7,0 m` → wygenerowane `7,5 m`.
  - DW668 `secondary ref=668` (way `97516557`, `1270858440`, `830421108`, `1270858434`), BDOT10k **`4,3 m`** → generator poszerzył do **`8,0 m`** (`PTB2022 §17 ust.1 standard`, z klinem `fork_taper` 15 m do 7,5 m przy `n504662421`).
  - Droga boczna `tertiary` (way `186190441`, 112,4 m), BDOT10k `5,0 m` → wygenerowane `6,0 m`.
- **Teren i orto**: NMT 2049², `missing_samples=0`, 106,67–118,30 m (śr. 110,721 m), kotwica z=113,28 m; orto 2025 8192² @ 0,25 m, `missing_pixels=0 / 67 108 864`.
- **Styk roczników NMT 2025 / 2024** (`audit10.py`, `probe10.py`, `nosurface10.py`):
  - Rdzeń 2049²: **535 970** węzłów z 2025 (`C-a-2-1`), **3 662 431** z 2024 (`C-a-2-2`), **0** nakładających się, **0** brakujących.
  - Sąsiedzi: `dk65-grajewo-09` używa `C-a-2-2` (2024), `dk65-grajewo-11` używa `C-a-2-1` (2025) i `C-a-2-2` (2024) — te same arkusze na krawędziach.
  - Wewnątrz kafla ukośny szew 2025↔2024 (`x=[738268, 738371]`, `n=2152` par 1 m): systematyczny offset `2025 − 2024` mediana **`+0,120 m`** (śr. `+0,121 m`, min `-0,290 m`, max **`+0,750 m`**; `|step|` p95 `0,280 m`, p99 `0,395 m`; `>0,15 m`: 770 par, `>0,30 m`: 71, `>0,50 m`: 9). Tło wewnątrz arkusza: mediana `0,03–0,04 m`, p95 `0,140 m`.
  - Surowy skok pod drogami: **DW668** (`738321.4, 631011.7`) **`+0,280 m / 1 m`**; **DK65** (`738273.1, 631969.5`) **`+0,240 m / 1 m`**.
  - **Po wygładzeniu `build_world`**: `terrain walls > 0,15 m: 0` (max `0,0`). Profil GLB wzdłuż `route_start.json` przechodzi płynnie (`113,237 → 113,727 m` na 20 m); max `|dz/ds| = 3,19 %` (przy `s=2082,1 m`, `738281.8, 631966.6`, limit `7 %`). Dla DK65 odcinek NW ma `profile_rms_vs_nmt_m = 0,024 m` (3× więcej niż odcinki wyłącznie w 2024: `0,008 m`). `verge_strips.steep_grass = 7` (max `0,5 m` przy NW szwie `738137.3, 632062.9`).
- **Świat**: **64 chunki GLB, 302 MiB High / 52 MiB Low**; 5 łańcuchów, 2 skrzyżowania; `road consistency: 0`; `far_field`: High **48 402** / Low **5 585**; KRTG 0,7 KB (1 SCC, 0 off-reach, 3 limit-tagged edges, 0 relacji zakazu skrętu; Nav bytes nie commitowane — ADR 0166). `markings`: P-1 centre line ×8, P-13 ×1; `lamps`: 117 z reguły (114 `lamp_10m` + 3 `lamp_old_steel_8m`); `guide_posts_u1a`: 46 prawych; `power_lines`: 8 (68 słupów). `advance_dropped`: `A-7` na `j:n1968851559` (ramię 112,4 m < 150 m).
- **Szwy planu** (oba kierunki):
  - `09→10`: plan `(740107.000, 630965.406)` way `1163944063` → węzeł brzegowy delta **`0,0000 m`** (`z_terrain=108,95 m`).
  - `10→11`: plan `(738125.155, 632063.000)` way `58807380` → węzeł brzegowy delta **`0,0000 m`** (`z_terrain=114,39 m`).
  - Najkrótsza trasa E→NW i NW→E: **`2266,441 m`**, 4 węzły (`Bw1163944063... → n504662421 → n1968851559 → Bw58807380...`).
- **Przeszkody na trasie** (`route_obstacles.py`, `nosurface10.py`): `colliders 0`, `visual 0`, **`no-surface 3 / 1134`** — wszystkie 3 leżą poza bboxem kafla (przesunięcie prawego pasa przy krawędziach szwów): `s=0,0 m` (`740107.82, 630966.95`, 0,82 m za `xmax`), `s=2264,13 m` (`738127.81, 632063.16`, 0,16 m za `ymax`), `s=2266,13 m` (`738126.23, 632064.38`, 1,38 m za `ymax`).
- **HGV / mosty / budowa / OSM**: PBF pokrywa pełny bbox (WGS84 `lon=[22.58904, 22.62142], lat=[53.48023, 53.49954]` ⊂ `[21.5846, 24.3147] × [52.2711, 55.0865]`). DK65: `maxaxleload=10`, `maxspeed=90`, brak `hgv`, `maxweight`, `maxheight`, `bridge`, `tunnel`, `construction`; 0 relacji `type=restriction`. Skrajnia zestawu UNVERIFIED.
- **Testy budżetowe**: `test_budget_0221 test_typology_0238 test_world_v31 test_hero_bridge` → **75 passed, 2 skipped, 135,06 s**.
- **Budżet kadru** (`mesh_budget.frame_estimate`, 12 kamer, WORKING_VALUE do pomiaru w playerze): max High **`1 737 486` tris** (`route_s1275`, ≤ 1,5–2 mln docs/06 §6), max Low **`371 308` tris** (`route_s1275`, ≤ 600 tys.).

## Istotne odkrycia względem rejestru (do decyzji lidera — `regions.py` nie zmienione)
1. **Brak flagi `rail=True`**: linia kolejowa **`Rail Baltica` nr 38** (OSM way `174136717`, zelektryfikowana 3000 V, 1435 mm, `maxspeed=100`) biegnie przez **cały kafel** równolegle ~18,8–24,8 m na południe od DK65 i **przecina DW668 w poziomie (`node 1778367998`, `739588.36, 631211.92`) zaledwie 26 m od skrzyżowania DK65×DW668** — wyraźnie widoczne na orto 2025 w `j_dk65_dw668_n504662421.jpg` i `overview_960.jpg`, brakuje w wygenerowanym świecie.
2. **Brak flagi `water=True`**: **`Kanał Rudzki`** (`way 491329197`, 77/415 węzłów w bbox + `natural=water way 98454276`, 166/272 węzłów w bbox), strumień `98071870`, rów `329312223` i 4 rowy `ditch` leżą w części NE kafla (nie przecinają dróg wewnątrz tego kafla).
3. **Błąd `qa_report.py` przy 0 budynkach**: `tools/worldgen/qa_report.py:425` rzuca `ValueError: max() iterable argument is empty` (poza naszym zakresem; wyrenderowane wcześniej `hillshade_roads.png` i `roads_confidence.png` obejrzane).

## Otwarte / następny krok dla lidera
1. Decyzja o włączeniu `rail=True` (ADR 0217 — przejazd na DW668 tuż przy DK65 i tor równoległy wzdłuż całego odcinka) oraz ewentualnie `water=True` (`Kanał Rudzki`) w `tools/worldgen/regions.py` + ewentualny przebieg `build_world`.
2. Decyzja o szerokości DW668 (`8,0 m` z reguły PTB2022 vs `4,3 m` w BDOT10k i na orto) oraz `117` latarniach z reguły na leśnym odcinku DK65.
3. Import Win64 + `visual-qa` High clear/overcast (przed/po) i przejazd szwów 09→10 i 10→11 w obie strony w playerze — oczekuje na uzgodnienie.
4. Raport `tools/worldgen/qa/seams.py` po zbudowaniu sąsiadów 09 i 11 + sprawdzenie `verge_strips.steep_grass=7` przy NW krawędzi.
5. Naprawa `tools/worldgen/qa_report.py:425` dla kafli z 0 budynkami.
